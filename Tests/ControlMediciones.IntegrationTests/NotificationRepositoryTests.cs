using ControlMediciones.Application.Security;
using ControlMediciones.Domain;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Identity;
using ControlMediciones.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ControlMediciones.IntegrationTests;

public sealed class NotificationRepositoryTests
{
    [Fact]
    public async Task AutomaticAlertsAreDeduplicatedAndScopedToManagementRoles()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ControlMedicionesDbContext>(options => options.UseSqlite(connection));
        services.AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<ControlMedicionesDbContext>()
            .AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ControlMedicionesDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in RoleNames.All)
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var administrator = await CreateUser(users, "admin@example.test", [RoleNames.Administrator]);
        var supervisor = await CreateUser(users, "supervisor@example.test", [RoleNames.Supervisor]);
        var technician = await CreateUser(users, "technician@example.test", [RoleNames.Technician]);

        var obra = new Obra("Obra con alertas", "Cliente", fechaLimiteEntrega: new DateOnly(2026, 1, 15));
        obra.Actualizar(obra.Nombre, obra.Cliente, null, null, new DateOnly(2026, 1, 15), EstadoObra.EnCurso, null);
        var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal 1", "Mano A", 1);
        var vivienda = new Vivienda(hierarchy.Mano.Id, "A");
        vivienda.EstablecerHabitaciones(["General"]);
        var room = vivienda.Habitaciones.Single();
        var point = new PuntoMedicion("GEN-1", "Caudal general", TipoPuntoMedicion.Admision, "l/s");
        var version = new VersionNormativa("RITE-ALERT", "Normativa alertas", new DateOnly(2026, 1, 1));
        var inspection = new Inspeccion(Guid.NewGuid(), vivienda.Id, technician.Id, new DateOnly(2026, 1, 9),
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        var measurement = new Medicion(inspection.Id, null, point.Id, point.Codigo, point.Nombre, point.Tipo,
            version.Codigo, 10m, point.Unidad, obligatoria: true);
        measurement.ActualizarValor(5m, technician.Id, null, DateTimeOffset.UtcNow);
        inspection.AgregarMedicion(measurement);
        inspection.RecalcularEstado(DateTimeOffset.UtcNow);
        dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
            vivienda, point, version, inspection);
        await dbContext.SaveChangesAsync();

        var repository = new NotificationRepository(dbContext, users);
        var today = new DateOnly(2026, 1, 10);
        await repository.EnsureAutomaticAlertsAsync(today, 30, CancellationToken.None);
        await repository.EnsureAutomaticAlertsAsync(today, 30, CancellationToken.None);

        var adminNotifications = await repository.GetForUserAsync(administrator.Id, false, CancellationToken.None);
        var supervisorNotifications = await repository.GetForUserAsync(supervisor.Id, false, CancellationToken.None);
        var technicianNotifications = await repository.GetForUserAsync(technician.Id, false, CancellationToken.None);

        Assert.Equal(2, adminNotifications.Count);
        Assert.Equal(2, supervisorNotifications.Count);
        Assert.Empty(technicianNotifications);
        Assert.Equal(2, await repository.CountUnreadAsync(administrator.Id, CancellationToken.None));

        var firstNotification = adminNotifications[0];
        Assert.True(await repository.MarkAsReadAsync(firstNotification.Id, administrator.Id, CancellationToken.None));
        Assert.Equal(1, await repository.CountUnreadAsync(administrator.Id, CancellationToken.None));
        Assert.False(await repository.MarkAsReadAsync(firstNotification.Id, technician.Id, CancellationToken.None));
    }

    private static async Task<ApplicationUser> CreateUser(UserManager<ApplicationUser> userManager, string email,
        IReadOnlyCollection<string> roles)
    {
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = email };
        var result = await userManager.CreateAsync(user, "Test-password1!");
        Assert.True(result.Succeeded, string.Join(";", result.Errors.Select(error => error.Description)));
        var roleResult = await userManager.AddToRolesAsync(user, roles);
        Assert.True(roleResult.Succeeded, string.Join(";", roleResult.Errors.Select(error => error.Description)));
        return user;
    }
}