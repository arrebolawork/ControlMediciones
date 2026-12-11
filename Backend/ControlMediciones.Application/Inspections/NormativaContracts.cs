using ControlMediciones.Domain;

namespace ControlMediciones.Application.Inspections;

public sealed record TipoHabitacionDto(Guid Id, string Codigo, string Nombre, bool Activo);

public sealed record PuntoMedicionDto(
    Guid Id,
    string Codigo,
    string Nombre,
    TipoPuntoMedicion Tipo,
    string Unidad,
    Guid? TipoHabitacionId,
    string? TipoHabitacionNombre,
    bool Activo);

public sealed record ReglaNormativaDto(
    Guid Id,
    Guid VersionNormativaId,
    Guid PuntoMedicionId,
    string PuntoCodigo,
    string PuntoNombre,
    decimal Minimo,
    string Unidad,
    bool Obligatoria);

public sealed record VersionNormativaDto(
    Guid Id,
    string Codigo,
    string Nombre,
    DateOnly VigenteDesde,
    DateOnly? VigenteHasta,
    EstadoVersionNormativa Estado,
    int ReglaCount);

public interface INormativaRepository
{
    Task<IReadOnlyList<TipoHabitacionDto>> GetTiposHabitacionAsync(CancellationToken cancellationToken);

    Task<TipoHabitacionDto?> GetTipoHabitacionDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<TipoHabitacion?> GetTipoHabitacionTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task AddTipoHabitacionAsync(TipoHabitacion tipo, CancellationToken cancellationToken);

    Task<PuntoMedicionDto?> GetPuntoMedicionDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PuntoMedicionDto>> GetPuntosMedicionAsync(CancellationToken cancellationToken);

    Task<PuntoMedicion?> GetPuntoMedicionTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task AddPuntoMedicionAsync(PuntoMedicion punto, CancellationToken cancellationToken);

    Task AddReglaNormativaAsync(ReglaNormativa regla, CancellationToken cancellationToken);

    Task<ReglaNormativa?> GetReglaNormativaTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<VersionNormativaDto>> GetVersionesNormativaAsync(CancellationToken cancellationToken);

    Task<VersionNormativaDto?> GetVersionNormativaDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<VersionNormativa?> GetVersionNormativaTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<VersionNormativa?> GetVersionNormativaAplicableAsync(DateOnly fecha, CancellationToken cancellationToken);

    Task<bool> ExisteCodigoVersionNormativaAsync(string codigo, Guid? excludingId,
        CancellationToken cancellationToken);

    Task AddVersionNormativaAsync(VersionNormativa version, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReglaNormativaDto>?> GetReglasVersionAsync(Guid versionId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}