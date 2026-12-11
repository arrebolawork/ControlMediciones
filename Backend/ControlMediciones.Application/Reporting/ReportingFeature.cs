using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Reporting;

public sealed record WorkDeadlineDto(Guid ObraId, string ObraNombre, DateOnly FechaLimite, bool Vencida);

public sealed record DashboardSummaryDto(
    int ObrasActivas,
    int ObrasCompletadas,
    int ViviendasPendientes,
    int ViviendasFavorables,
    int ViviendasDesfavorables,
    int InspeccionesIncompletas,
    int ObrasProximasAVencer,
    int ObrasVencidas,
    IReadOnlyList<WorkDeadlineDto> ProximasFechasLimite);

public sealed record PortalStatisticsDto(
    Guid PortalId,
    string PortalNombre,
    int ViviendasTotales,
    int ViviendasPendientes,
    int ViviendasFavorables,
    int ViviendasDesfavorables,
    int InspeccionesIncompletas);

public sealed record ResultGroupDto(string Clave, int Favorables, int Desfavorables, int Incompletas);

public sealed record AnalyticsDto(
    int TotalInspecciones,
    int Favorables,
    int Desfavorables,
    int Incompletas,
    IReadOnlyList<ResultGroupDto> PorFecha,
    IReadOnlyList<ResultGroupDto> PorTecnico,
    IReadOnlyList<ResultGroupDto> PorNormativa);

public sealed record WorkComparisonDto(
    Guid ObraId,
    string ObraNombre,
    int ViviendasTotales,
    int Pendientes,
    int Favorables,
    int Desfavorables,
    int Incompletas);

public sealed record AnalyticsFilter(
    DateOnly? Desde,
    DateOnly? Hasta,
    Guid? ObraId,
    Guid? PortalId,
    string? TecnicoId,
    string? VersionNormativa);

public interface IReportingRepository
{
    Task<DashboardSummaryDto> GetDashboardAsync(DateOnly fecha, int diasProximos,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PortalStatisticsDto>?> GetEstadisticasPortalesAsync(Guid obraId,
        CancellationToken cancellationToken);

    Task<AnalyticsDto> GetAnaliticaAsync(AnalyticsFilter filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<WorkComparisonDto>> CompararObrasAsync(IReadOnlyCollection<Guid> obraIds,
        CancellationToken cancellationToken);
}

public sealed record GetDashboardQuery(DateOnly? Fecha, int DiasProximos = 30) : IRequest<DashboardSummaryDto>;

public sealed class GetDashboardQueryValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardQueryValidator() => RuleFor(query => query.DiasProximos).InclusiveBetween(1, 90);
}

public sealed class GetDashboardQueryHandler(IReportingRepository repository)
    : IRequestHandler<GetDashboardQuery, DashboardSummaryDto>
{
    public Task<DashboardSummaryDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken) =>
        repository.GetDashboardAsync(request.Fecha ?? DateOnly.FromDateTime(DateTime.UtcNow),
            request.DiasProximos, cancellationToken);
}

public sealed record GetEstadisticasPortalesQuery(Guid ObraId)
    : IRequest<IReadOnlyList<PortalStatisticsDto>?>;

public sealed class GetEstadisticasPortalesQueryValidator : AbstractValidator<GetEstadisticasPortalesQuery>
{
    public GetEstadisticasPortalesQueryValidator() => RuleFor(query => query.ObraId).NotEmpty();
}

public sealed class GetEstadisticasPortalesQueryHandler(IReportingRepository repository)
    : IRequestHandler<GetEstadisticasPortalesQuery, IReadOnlyList<PortalStatisticsDto>?>
{
    public Task<IReadOnlyList<PortalStatisticsDto>?> Handle(GetEstadisticasPortalesQuery request,
        CancellationToken cancellationToken) =>
        repository.GetEstadisticasPortalesAsync(request.ObraId, cancellationToken);
}

public sealed record GetAnaliticaQuery(
    DateOnly? Desde,
    DateOnly? Hasta,
    Guid? ObraId,
    Guid? PortalId,
    string? TecnicoId,
    string? VersionNormativa) : IRequest<AnalyticsDto>;

public sealed class GetAnaliticaQueryValidator : AbstractValidator<GetAnaliticaQuery>
{
    public GetAnaliticaQueryValidator()
    {
        RuleFor(query => query).Must(query => !query.Desde.HasValue || !query.Hasta.HasValue
            || query.Desde.Value <= query.Hasta.Value).WithMessage("La fecha inicial no puede ser posterior a la final.");
        RuleFor(query => query.ObraId).Must(id => !id.HasValue || id.Value != Guid.Empty);
        RuleFor(query => query.PortalId).Must(id => !id.HasValue || id.Value != Guid.Empty);
        RuleFor(query => query.TecnicoId).MaximumLength(256);
        RuleFor(query => query.VersionNormativa).MaximumLength(40);
    }
}

public sealed class GetAnaliticaQueryHandler(IReportingRepository repository)
    : IRequestHandler<GetAnaliticaQuery, AnalyticsDto>
{
    public Task<AnalyticsDto> Handle(GetAnaliticaQuery request, CancellationToken cancellationToken) =>
        repository.GetAnaliticaAsync(new AnalyticsFilter(request.Desde, request.Hasta, request.ObraId,
            request.PortalId, request.TecnicoId, request.VersionNormativa), cancellationToken);
}

public sealed record CompararObrasQuery(IReadOnlyCollection<Guid> ObraIds)
    : IRequest<IReadOnlyList<WorkComparisonDto>>;

public sealed class CompararObrasQueryValidator : AbstractValidator<CompararObrasQuery>
{
    public CompararObrasQueryValidator()
    {
        RuleFor(query => query.ObraIds).NotNull().Must(ids => ids is { Count: >= 2 and <= 5 });
        RuleFor(query => query.ObraIds)
            .Must(ids => ids is not null && ids.All(id => id != Guid.Empty) && ids.Distinct().Count() == ids.Count)
            .WithMessage("Selecciona entre 2 y 5 obras distintas.");
    }
}

public sealed class CompararObrasQueryHandler(IReportingRepository repository)
    : IRequestHandler<CompararObrasQuery, IReadOnlyList<WorkComparisonDto>>
{
    public Task<IReadOnlyList<WorkComparisonDto>> Handle(CompararObrasQuery request,
        CancellationToken cancellationToken) => repository.CompararObrasAsync(request.ObraIds, cancellationToken);
}