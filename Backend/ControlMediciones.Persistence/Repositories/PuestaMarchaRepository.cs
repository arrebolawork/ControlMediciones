using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class PuestaMarchaRepository(ControlMedicionesDbContext dbContext) : IPuestaMarchaRepository
{
    public async Task<IReadOnlyDictionary<string, bool>?> GetEstadosAsync(Guid viviendaId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Viviendas.AnyAsync(vivienda => vivienda.Id == viviendaId, cancellationToken))
        {
            return null;
        }

        return await dbContext.TareasPuestaMarcha.AsNoTracking()
            .Where(tarea => tarea.ViviendaId == viviendaId)
            .ToDictionaryAsync(tarea => tarea.Clave, tarea => tarea.Completada, cancellationToken);
    }

    public async Task<bool> ActualizarEstadoAsync(Guid viviendaId, string clave, bool completada,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Viviendas.AnyAsync(vivienda => vivienda.Id == viviendaId, cancellationToken))
        {
            return false;
        }

        var tarea = await dbContext.TareasPuestaMarcha.SingleOrDefaultAsync(
            item => item.ViviendaId == viviendaId && item.Clave == clave, cancellationToken);
        if (tarea is null)
        {
            await dbContext.TareasPuestaMarcha.AddAsync(new TareaPuestaMarcha(viviendaId, clave, completada),
                cancellationToken);
        }
        else
        {
            tarea.ActualizarEstado(completada);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}