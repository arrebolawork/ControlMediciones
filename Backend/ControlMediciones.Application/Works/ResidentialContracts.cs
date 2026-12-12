using ControlMediciones.Application.Common;
using ControlMediciones.Domain;

namespace ControlMediciones.Application.Works;

public sealed record PortalDto(
    Guid Id,
    Guid ObraId,
    string ObraNombre,
    string Nombre,
    string? Observaciones,
    int ManoCount,
    int ViviendaCount);

public sealed record ManoDto(
    Guid Id,
    Guid PortalId,
    string PortalNombre,
    Guid EscaleraId,
    string EscaleraNombre,
    Guid PlantaId,
    int PlantaNumero,
    string Nombre,
    int NumeroHabitacionesPredeterminado,
    int ViviendaCount);

public sealed record ViviendaDto(
    Guid Id,
    Guid ObraId,
    string ObraNombre,
    Guid PortalId,
    string PortalNombre,
    Guid EscaleraId,
    string EscaleraNombre,
    Guid PlantaId,
    Guid ManoId,
    string ManoNombre,
    int Planta,
    string Puerta,
    EstadoVivienda Estado,
    string? Observaciones,
    int HabitacionCount);

public sealed record HabitacionDto(Guid Id, Guid ViviendaId, string Nombre,
    Guid? TipoHabitacionId, string? TipoHabitacionNombre);

public sealed record ViviendaFilters(string? Search, EstadoVivienda? Estado, int Page, int PageSize);

public interface IResidentialRepository
{
    Task<IReadOnlyList<PortalDto>> GetPortalesByObraAsync(Guid obraId, CancellationToken cancellationToken);

    Task<PortalDto?> GetPortalDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<Portal?> GetPortalTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> PortalExistsAsync(Guid id, CancellationToken cancellationToken);

    Task AddPortalAsync(Portal portal, CancellationToken cancellationToken);

    Task RemovePortalAsync(Portal portal);

    Task<IReadOnlyList<ManoDto>> GetManosByPortalAsync(Guid portalId, CancellationToken cancellationToken);

    Task<ManoDto?> GetManoDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<Mano?> GetManoTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ManoExistsAsync(Guid id, CancellationToken cancellationToken);

    Task AddManoAsync(Mano mano, CancellationToken cancellationToken);

    Task<Planta?> GetOrCreateDefaultPlantaAsync(Guid portalId, CancellationToken cancellationToken);

    Task<Mano?> GetOrCreateManoForPlantaAsync(Guid manoId, int numeroPlanta, CancellationToken cancellationToken);

    Task RemoveManoAsync(Mano mano);

    Task<PagedResult<ViviendaDto>> GetViviendasByObraAsync(Guid obraId, ViviendaFilters filters,
        CancellationToken cancellationToken);

    Task<PagedResult<ViviendaDto>> GetViviendasByPortalAsync(Guid portalId, ViviendaFilters filters,
        CancellationToken cancellationToken);

    Task<PagedResult<ViviendaDto>> GetViviendasByManoAsync(Guid manoId, ViviendaFilters filters,
        CancellationToken cancellationToken);

    Task<ViviendaDto?> GetViviendaDtoAsync(Guid id, CancellationToken cancellationToken);

    Task<Vivienda?> GetViviendaTrackedAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ViviendaExistsAsync(Guid id, CancellationToken cancellationToken);

    Task AddViviendaAsync(Vivienda vivienda, CancellationToken cancellationToken);

    Task RemoveViviendaAsync(Vivienda vivienda);

    Task<IReadOnlyList<HabitacionDto>> GetHabitacionesAsync(Guid viviendaId, CancellationToken cancellationToken);

    void AddHabitaciones(IEnumerable<Habitacion> habitaciones);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}