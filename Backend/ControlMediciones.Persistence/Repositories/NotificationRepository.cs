using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Notifications;
using ControlMediciones.Application.Security;
using ControlMediciones.Domain;
using ControlMediciones.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class NotificationRepository(
    ControlMedicionesDbContext dbContext,
    UserManager<ApplicationUser> userManager) : INotificationRepository
{
    public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(string userId, bool soloNoLeidas,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Notificaciones.AsNoTracking().Where(notification => notification.UsuarioId == userId);
        if (soloNoLeidas)
        {
            query = query.Where(notification => notification.LeidaEnUtc == null);
        }

        return await query.OrderByDescending(notification => notification.CreadaEnUtcTicks)
            .Take(100)
            .Select(notification => new NotificationDto(notification.Id, notification.Tipo,
                notification.Titulo, notification.Mensaje, notification.Ruta,
                notification.CreadaEnUtc, notification.LeidaEnUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountUnreadAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.Notificaciones.CountAsync(notification => notification.UsuarioId == userId
            && notification.LeidaEnUtc == null, cancellationToken);

    public async Task<bool> MarkAsReadAsync(Guid id, string userId, CancellationToken cancellationToken)
    {
        var notification = await dbContext.Notificaciones.SingleOrDefaultAsync(item => item.Id == id
            && item.UsuarioId == userId, cancellationToken);
        if (notification is null)
        {
            return false;
        }

        notification.MarcarLeida(DateTimeOffset.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task EnsureAutomaticAlertsAsync(DateOnly today, int upcomingDays,
        CancellationToken cancellationToken)
    {
        var roles = new[] { RoleNames.Administrator, RoleNames.Supervisor };
        var recipients = await GetRecipientsAsync(roles);
        if (recipients.Count == 0)
        {
            return;
        }

        var activeStates = new[] { EstadoObra.Planificada, EstadoObra.EnCurso };
        var upcomingUntil = today.AddDays(upcomingDays);
        var works = await dbContext.Obras.AsNoTracking()
            .Where(obra => activeStates.Contains(obra.Estado) && obra.FechaLimiteEntrega.HasValue
                && obra.FechaLimiteEntrega.Value <= upcomingUntil)
            .Select(obra => new { obra.Id, obra.Nombre, Fecha = obra.FechaLimiteEntrega!.Value })
            .ToListAsync(cancellationToken);

        var inspectionSince = today.AddDays(-30);
        var unfavorableInspections = await dbContext.Inspecciones.AsNoTracking()
            .Where(inspection => inspection.Estado == EstadoInspeccion.Desfavorable
                && inspection.Fecha >= inspectionSince)
            .Select(inspection => new
            {
                inspection.Id,
                inspection.ViviendaId,
                inspection.Fecha,
                WorkName = inspection.Vivienda!.Mano!.Planta!.Escalera!.Portal!.Obra!.Nombre,
                PortalName = inspection.Vivienda.Mano.Planta.Escalera.Portal!.Nombre,
                Planta = inspection.Vivienda.Mano.Planta.Numero,
                inspection.Vivienda.Puerta
            })
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var work in works)
        {
            var overdue = work.Fecha < today;
            var type = overdue ? TipoNotificacion.PlazoVencido : TipoNotificacion.PlazoProximo;
            var key = $"obra:{work.Id:N}:{work.Fecha:yyyyMMdd}:{type}";
            var title = overdue ? "Obra fuera de plazo" : "Próxima fecha límite";
            var message = overdue
                ? $"La obra {work.Nombre} superó su fecha límite del {work.Fecha:dd/MM/yyyy}."
                : $"La obra {work.Nombre} tiene una fecha límite el {work.Fecha:dd/MM/yyyy}.";
            await AddForRecipientsAsync(recipients, key, type, title, message, $"/obras/{work.Id}", now,
                cancellationToken);
        }

        foreach (var inspection in unfavorableInspections)
        {
            var key = $"inspeccion-desfavorable:{inspection.Id:N}";
            var message = $"La vivienda {inspection.Planta}º {inspection.Puerta} del portal {inspection.PortalName}, obra {inspection.WorkName}, tiene una inspección desfavorable.";
            await AddForRecipientsAsync(recipients, key, TipoNotificacion.ResultadoDesfavorable,
                "Resultado de inspección desfavorable", message,
                $"/viviendas/{inspection.ViviendaId}/inspecciones", now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ApplicationUser>> GetRecipientsAsync(IEnumerable<string> roles)
    {
        var recipients = new Dictionary<string, ApplicationUser>(StringComparer.Ordinal);
        foreach (var role in roles)
        {
            foreach (var user in await userManager.GetUsersInRoleAsync(role))
            {
                recipients[user.Id] = user;
            }
        }

        return recipients.Values.ToArray();
    }

    private async Task AddForRecipientsAsync(IReadOnlyList<ApplicationUser> recipients, string key,
        TipoNotificacion type, string title, string message, string route, DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken)
    {
        foreach (var user in recipients)
        {
            var exists = await dbContext.Notificaciones.AnyAsync(notification => notification.UsuarioId == user.Id
                && notification.Clave == key, cancellationToken);
            if (!exists)
            {
                await dbContext.Notificaciones.AddAsync(new Notificacion(user.Id, key, type, title,
                    message, route, createdAtUtc), cancellationToken);
            }
        }
    }
}