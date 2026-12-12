using ControlMediciones.Application.Reporting;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class ReportingRepository(ControlMedicionesDbContext dbContext) : IReportingRepository
{
    public async Task<DashboardSummaryDto> GetDashboardAsync(DateOnly fecha, int diasProximos,
        CancellationToken cancellationToken)
    {
        var estadosActivos = new[] { EstadoObra.Planificada, EstadoObra.EnCurso };
        var obrasActivas = await dbContext.Obras.AsNoTracking()
            .CountAsync(obra => estadosActivos.Contains(obra.Estado), cancellationToken);
        var obrasCompletadas = await dbContext.Obras.AsNoTracking()
            .CountAsync(obra => obra.Estado == EstadoObra.Completada, cancellationToken);
        var viviendasPendientes = await dbContext.Viviendas.AsNoTracking()
            .CountAsync(vivienda => !dbContext.Inspecciones.Any(inspeccion => inspeccion.ViviendaId == vivienda.Id),
                cancellationToken);
        var latestStatuses = await GetLatestStatusAsync(dbContext.Inspecciones.AsNoTracking(), cancellationToken);
        var viviendasFavorables = latestStatuses.Count(item => item.Estado == EstadoInspeccion.Favorable);
        var viviendasDesfavorables = latestStatuses.Count(item => item.Estado == EstadoInspeccion.Desfavorable);
        var inspeccionesIncompletas = latestStatuses.Count(item => item.Estado == EstadoInspeccion.Incompleta);

        var activosConFecha = dbContext.Obras.AsNoTracking()
            .Where(obra => estadosActivos.Contains(obra.Estado) && obra.FechaLimiteEntrega.HasValue);
        var hasta = fecha.AddDays(diasProximos);
        var proximas = await activosConFecha
            .Where(obra => obra.FechaLimiteEntrega >= fecha && obra.FechaLimiteEntrega <= hasta)
            .OrderBy(obra => obra.FechaLimiteEntrega)
            .ThenBy(obra => obra.Nombre)
            .Take(10)
            .Select(obra => new WorkDeadlineDto(obra.Id, obra.Nombre, obra.FechaLimiteEntrega!.Value, false))
            .ToListAsync(cancellationToken);
        var vencidas = await activosConFecha
            .CountAsync(obra => obra.FechaLimiteEntrega < fecha, cancellationToken);

        return new DashboardSummaryDto(obrasActivas, obrasCompletadas, viviendasPendientes,
            viviendasFavorables, viviendasDesfavorables, inspeccionesIncompletas,
            proximas.Count, vencidas, proximas);
    }

    public async Task<IReadOnlyList<PortalStatisticsDto>?> GetEstadisticasPortalesAsync(Guid obraId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Obras.AsNoTracking().AnyAsync(obra => obra.Id == obraId, cancellationToken))
        {
            return null;
        }

        var dwellings = await dbContext.Viviendas.AsNoTracking()
            .Where(vivienda => vivienda.Mano!.Planta!.Escalera!.Portal!.ObraId == obraId)
            .Select(vivienda => new PortalDwelling(vivienda.Mano!.Planta!.Escalera!.PortalId,
                vivienda.Mano.Planta.Escalera.Portal!.Nombre, vivienda.Id))
            .ToListAsync(cancellationToken);
        var dwellingIds = dwellings.Select(dwelling => dwelling.ViviendaId).ToArray();
        var latest = await GetLatestStatusAsync(dbContext.Inspecciones.AsNoTracking()
            .Where(inspeccion => dwellingIds.Contains(inspeccion.ViviendaId)), cancellationToken);
        var statuses = latest.ToDictionary(item => item.ViviendaId, item => (EstadoInspeccion?)item.Estado);

        return dwellings.GroupBy(dwelling => new { dwelling.PortalId, dwelling.PortalNombre })
            .OrderBy(group => group.Key.PortalNombre)
            .Select(group =>
            {
                var homeStatuses = group.Select(dwelling => statuses.GetValueOrDefault(dwelling.ViviendaId))
                    .ToArray();
                return new PortalStatisticsDto(group.Key.PortalId, group.Key.PortalNombre, group.Count(),
                    homeStatuses.Count(status => status is null),
                    homeStatuses.Count(status => status == EstadoInspeccion.Favorable),
                    homeStatuses.Count(status => status == EstadoInspeccion.Desfavorable),
                    homeStatuses.Count(status => status == EstadoInspeccion.Incompleta));
            })
            .ToArray();
    }

    public async Task<AnalyticsDto> GetAnaliticaAsync(AnalyticsFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Inspecciones.AsNoTracking().AsQueryable();
        if (filter.Desde.HasValue)
        {
            query = query.Where(inspeccion => inspeccion.Fecha >= filter.Desde.Value);
        }

        if (filter.Hasta.HasValue)
        {
            query = query.Where(inspeccion => inspeccion.Fecha <= filter.Hasta.Value);
        }

        if (filter.ObraId.HasValue)
        {
            query = query.Where(inspeccion => inspeccion.Vivienda!.Mano!.Planta!.Escalera!.Portal!.ObraId
                == filter.ObraId.Value);
        }

        if (filter.PortalId.HasValue)
        {
            query = query.Where(inspeccion => inspeccion.Vivienda!.Mano!.Planta!.Escalera!.PortalId
                == filter.PortalId.Value);
        }

        var technician = filter.TecnicoId?.Trim();
        if (!string.IsNullOrEmpty(technician))
        {
            query = query.Where(inspeccion => inspeccion.TecnicoId == technician);
        }

        var version = filter.VersionNormativa?.Trim();
        if (!string.IsNullOrEmpty(version))
        {
            query = query.Where(inspeccion => inspeccion.VersionNormativaCodigo == version);
        }

        var total = await query.CountAsync(cancellationToken);
        var statuses = await query.GroupBy(inspeccion => inspeccion.Estado)
            .Select(group => new { Estado = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var byDateValues = await query.GroupBy(inspeccion => inspeccion.Fecha)
            .Select(group => new DateResultGroup(group.Key,
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Favorable),
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Desfavorable),
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Incompleta)))
            .ToListAsync(cancellationToken);
        var byTechnician = await query.GroupBy(inspeccion => inspeccion.TecnicoId)
            .Select(group => new ResultGroupValues(group.Key,
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Favorable),
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Desfavorable),
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Incompleta)))
            .ToListAsync(cancellationToken);
        var byNormativa = await query.GroupBy(inspeccion => inspeccion.VersionNormativaCodigo)
            .Select(group => new ResultGroupValues(group.Key,
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Favorable),
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Desfavorable),
                group.Count(inspeccion => inspeccion.Estado == EstadoInspeccion.Incompleta)))
            .ToListAsync(cancellationToken);

        return new AnalyticsDto(total,
            Count(EstadoInspeccion.Favorable), Count(EstadoInspeccion.Desfavorable), Count(EstadoInspeccion.Incompleta),
            byDateValues.Select(group => new ResultGroupDto(group.Fecha.ToString("yyyy-MM-dd"),
                group.Favorables, group.Desfavorables, group.Incompletas)).ToArray(),
            byTechnician.Select(ToDto).ToArray(), byNormativa.Select(ToDto).ToArray());

        int Count(EstadoInspeccion state) => statuses.SingleOrDefault(item => item.Estado == state)?.Count ?? 0;
    }

    public async Task<IReadOnlyList<WorkComparisonDto>> CompararObrasAsync(IReadOnlyCollection<Guid> obraIds,
        CancellationToken cancellationToken)
    {
        var works = await dbContext.Obras.AsNoTracking()
            .Where(obra => obraIds.Contains(obra.Id))
            .Select(obra => new { obra.Id, obra.Nombre })
            .ToListAsync(cancellationToken);
        var dwellings = await dbContext.Viviendas.AsNoTracking()
            .Where(vivienda => obraIds.Contains(vivienda.Mano!.Planta!.Escalera!.Portal!.ObraId))
            .Select(vivienda => new WorkDwelling(vivienda.Mano!.Planta!.Escalera!.Portal!.ObraId,
                vivienda.Mano.Planta.Escalera.Portal!.Obra!.Nombre, vivienda.Id))
            .ToListAsync(cancellationToken);
        var dwellingIds = dwellings.Select(dwelling => dwelling.ViviendaId).ToArray();
        var latest = await GetLatestStatusAsync(dbContext.Inspecciones.AsNoTracking()
            .Where(inspeccion => dwellingIds.Contains(inspeccion.ViviendaId)), cancellationToken);
        var statuses = latest.ToDictionary(item => item.ViviendaId, item => (EstadoInspeccion?)item.Estado);

        return works.Select(work =>
        {
            var homes = dwellings.Where(dwelling => dwelling.ObraId == work.Id).ToArray();
            var homeStatuses = homes.Select(dwelling => statuses.GetValueOrDefault(dwelling.ViviendaId)).ToArray();
            return new WorkComparisonDto(work.Id, work.Nombre, homes.Length,
                homeStatuses.Count(status => status is null),
                homeStatuses.Count(status => status == EstadoInspeccion.Favorable),
                homeStatuses.Count(status => status == EstadoInspeccion.Desfavorable),
                homeStatuses.Count(status => status == EstadoInspeccion.Incompleta));
        }).ToArray();
    }

    private static async Task<IReadOnlyList<LatestInspectionStatus>> GetLatestStatusAsync(
        IQueryable<Inspeccion> inspections, CancellationToken cancellationToken)
    {
        var latestDates = inspections.GroupBy(inspeccion => inspeccion.ViviendaId)
            .Select(group => new { ViviendaId = group.Key, Fecha = group.Max(inspeccion => inspeccion.Fecha) });
        var candidates = await (
            from inspection in inspections
            join latest in latestDates
                on new { inspection.ViviendaId, inspection.Fecha }
                equals new { latest.ViviendaId, latest.Fecha }
            select new LatestInspectionCandidate(inspection.ViviendaId, inspection.Estado, inspection.CreadaEnUtc))
            .ToListAsync(cancellationToken);

        return candidates.GroupBy(candidate => candidate.ViviendaId)
            .Select(group => group.OrderByDescending(candidate => candidate.CreadaEnUtc).First())
            .Select(candidate => new LatestInspectionStatus(candidate.ViviendaId, candidate.Estado))
            .ToArray();
    }

    private static ResultGroupDto ToDto(ResultGroupValues values) =>
        new(values.Clave, values.Favorables, values.Desfavorables, values.Incompletas);

    private sealed record PortalDwelling(Guid PortalId, string PortalNombre, Guid ViviendaId);

    private sealed record WorkDwelling(Guid ObraId, string ObraNombre, Guid ViviendaId);

    private sealed record LatestInspectionStatus(Guid ViviendaId, EstadoInspeccion Estado);

    private sealed record LatestInspectionCandidate(Guid ViviendaId, EstadoInspeccion Estado,
        DateTimeOffset CreadaEnUtc);

    private sealed record DateResultGroup(DateOnly Fecha, int Favorables, int Desfavorables, int Incompletas);

    private sealed record ResultGroupValues(string Clave, int Favorables, int Desfavorables, int Incompletas);
}