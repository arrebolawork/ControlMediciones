using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Common;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class InspectionRepository(ControlMedicionesDbContext dbContext) : IInspectionRepository
{
    public async Task<IReadOnlyList<InspeccionListDto>> GetInspeccionesByViviendaAsync(Guid viviendaId,
        CancellationToken cancellationToken) =>
        await dbContext.Inspecciones.AsNoTracking()
            .Where(inspeccion => inspeccion.ViviendaId == viviendaId)
            .OrderByDescending(inspeccion => inspeccion.Fecha)
            .ThenByDescending(inspeccion => inspeccion.Id)
            .Select(inspeccion => new InspeccionListDto(
                inspeccion.Id,
                inspeccion.ViviendaId,
                inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.ObraId,
                inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.Obra!.Nombre,
                inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.Nombre,
                inspeccion.Vivienda!.Mano!.Planta!.Numero,
                inspeccion.Vivienda.Puerta,
                inspeccion.VersionNormativaCodigo,
                inspeccion.Fecha,
                inspeccion.TecnicoId,
                inspeccion.Estado,
                inspeccion.Mediciones.Count,
                inspeccion.Mediciones.Count(medicion => medicion.Valor.HasValue),
                inspeccion.CreadaEnUtc))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InspeccionListDto>> GetInspeccionesByTecnicoAsync(string tecnicoId,
        CancellationToken cancellationToken) =>
        await dbContext.Inspecciones.AsNoTracking()
            .Where(inspeccion => inspeccion.TecnicoId == tecnicoId)
            .OrderByDescending(inspeccion => inspeccion.Fecha)
            .ThenByDescending(inspeccion => inspeccion.Id)
            .Select(inspeccion => new InspeccionListDto(
                inspeccion.Id,
                inspeccion.ViviendaId,
                inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.ObraId,
                inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.Obra!.Nombre,
                inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.Nombre,
                inspeccion.Vivienda!.Mano!.Planta!.Numero,
                inspeccion.Vivienda.Puerta,
                inspeccion.VersionNormativaCodigo,
                inspeccion.Fecha,
                inspeccion.TecnicoId,
                inspeccion.Estado,
                inspeccion.Mediciones.Count,
                inspeccion.Mediciones.Count(medicion => medicion.Valor.HasValue),
                inspeccion.CreadaEnUtc))
            .ToListAsync(cancellationToken);

    public Task<InspeccionDto?> GetInspeccionDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Inspecciones.AsNoTracking()
            .Where(inspeccion => inspeccion.Id == id)
            .Select(inspeccion => new InspeccionDto(
                inspeccion.Id,
                inspeccion.Revision,
                inspeccion.ViviendaId,
                inspeccion.TecnicoId,
                inspeccion.Fecha,
                inspeccion.VersionNormativaId,
                inspeccion.VersionNormativaCodigo,
                inspeccion.Estado,
                inspeccion.CreadaEnUtc,
                inspeccion.Mediciones.OrderBy(medicion => medicion.CodigoPuntoAplicado)
                    .ThenBy(medicion => medicion.Habitacion!.Nombre)
                    .Select(medicion => new MedicionDto(
                        medicion.Id,
                        medicion.HabitacionId,
                        medicion.Habitacion == null ? null : medicion.Habitacion.Nombre,
                        medicion.PuntoMedicionId,
                        medicion.CodigoPuntoAplicado,
                        medicion.NombrePuntoAplicado,
                        medicion.TipoPuntoAplicado,
                        medicion.VersionNormativaAplicada,
                        medicion.MinimoAplicado,
                        medicion.UnidadAplicada,
                        medicion.Obligatoria,
                        medicion.Valor,
                        medicion.Observaciones,
                        medicion.Resultado))
                    .ToArray()))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Inspeccion?> GetInspeccionTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Inspecciones.Include(inspeccion => inspeccion.Mediciones)
            .SingleOrDefaultAsync(inspeccion => inspeccion.Id == id, cancellationToken);

    public Task<Medicion?> GetMedicionTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Mediciones.Include(medicion => medicion.Inspeccion)
            .ThenInclude(inspeccion => inspeccion!.Mediciones)
            .SingleOrDefaultAsync(medicion => medicion.Id == id, cancellationToken);

    public Task<OperacionSincronizacion?> GetSyncOperationAsync(Guid operationId, string userId,
        CancellationToken cancellationToken) =>
        dbContext.OperacionesSincronizacion.SingleOrDefaultAsync(operation => operation.OperationId == operationId
            && operation.UserId == userId, cancellationToken);

    public async Task AddInspeccionAsync(Inspeccion inspeccion, CancellationToken cancellationToken)
    {
        await dbContext.Inspecciones.AddAsync(inspeccion, cancellationToken);
    }

    public async Task AddAuditEntryAsync(AuditEntry entry, CancellationToken cancellationToken)
    {
        await dbContext.Auditoria.AddAsync(entry, cancellationToken);
    }

    public async Task AddSyncOperationAsync(OperacionSincronizacion operation, CancellationToken cancellationToken)
    {
        await dbContext.OperacionesSincronizacion.AddAsync(operation, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditEntryDto>?> GetAuditoriaAsync(Guid inspeccionId,
        CancellationToken cancellationToken)
    {
        var medicionIds = await dbContext.Mediciones.AsNoTracking()
            .Where(medicion => medicion.InspeccionId == inspeccionId)
            .Select(medicion => medicion.Id)
            .ToListAsync(cancellationToken);

        var inspectionExists = await dbContext.Inspecciones.AsNoTracking()
            .AnyAsync(inspeccion => inspeccion.Id == inspeccionId, cancellationToken);
        if (!inspectionExists)
        {
            return null;
        }

        var entries = await dbContext.Auditoria.AsNoTracking()
            .Where(entry => (entry.EntityType == nameof(Inspeccion) && entry.EntityId == inspeccionId)
                || (entry.EntityType == nameof(Medicion) && medicionIds.Contains(entry.EntityId)))
            .Select(entry => new AuditEntryDto(entry.Id, entry.ActorId, entry.Action, entry.Field,
                entry.OldValue, entry.NewValue, entry.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return entries.OrderByDescending(entry => entry.OccurredAtUtc).ToArray();
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException("La inspección fue modificada por otra operación.", exception);
        }
    }
}