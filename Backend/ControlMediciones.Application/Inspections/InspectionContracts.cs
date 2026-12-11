using ControlMediciones.Domain;

namespace ControlMediciones.Application.Inspections;

public sealed record MedicionDto(
    Guid Id,
    Guid? HabitacionId,
    string? HabitacionNombre,
    Guid PuntoMedicionId,
    string CodigoPunto,
    string NombrePunto,
    TipoPuntoMedicion TipoPunto,
    string VersionNormativa,
    decimal MinimoAplicado,
    string UnidadAplicada,
    bool Obligatoria,
    decimal? Valor,
    string? Observaciones,
    ResultadoMedicion Resultado);

public sealed record InspeccionDto(
    Guid Id,
    int Revision,
    Guid ViviendaId,
    string TecnicoId,
    DateOnly Fecha,
    Guid VersionNormativaId,
    string VersionNormativa,
    EstadoInspeccion Estado,
    DateTimeOffset CreadaEnUtc,
    IReadOnlyList<MedicionDto> Mediciones);

public sealed record InspeccionListDto(
    Guid Id,
    Guid ViviendaId,
    Guid ObraId,
    string ObraNombre,
    string PortalNombre,
    int Planta,
    string Puerta,
    string VersionNormativa,
    DateOnly Fecha,
    string TecnicoId,
    EstadoInspeccion Estado,
    int TotalMediciones,
    int MedicionesRegistradas,
    DateTimeOffset CreadaEnUtc);

public sealed record AuditEntryDto(
    Guid Id,
    string ActorId,
    string Action,
    string Field,
    string? OldValue,
    string? NewValue,
    DateTimeOffset OccurredAtUtc);

public interface IInspectionRepository
{
    Task<IReadOnlyList<InspeccionListDto>> GetInspeccionesByViviendaAsync(Guid viviendaId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InspeccionListDto>> GetInspeccionesByTecnicoAsync(string tecnicoId,
        CancellationToken cancellationToken);

    Task<InspeccionDto?> GetInspeccionDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<Inspeccion?> GetInspeccionTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<Medicion?> GetMedicionTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<OperacionSincronizacion?> GetSyncOperationAsync(Guid operationId, string userId,
        CancellationToken cancellationToken);

    Task AddInspeccionAsync(Inspeccion inspeccion, CancellationToken cancellationToken);

    Task AddAuditEntryAsync(AuditEntry entry, CancellationToken cancellationToken);

    Task AddSyncOperationAsync(OperacionSincronizacion operation, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuditEntryDto>?> GetAuditoriaAsync(Guid inspeccionId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}