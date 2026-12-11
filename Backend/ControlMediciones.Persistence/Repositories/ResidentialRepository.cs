using ControlMediciones.Application.Common;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class ResidentialRepository(ControlMedicionesDbContext dbContext) : IResidentialRepository
{
    public async Task<IReadOnlyList<PortalDto>> GetPortalesByObraAsync(Guid obraId, CancellationToken cancellationToken) =>
        await dbContext.Portales.AsNoTracking()
            .Where(portal => portal.ObraId == obraId)
            .OrderBy(portal => portal.Nombre)
            .Select(portal => new PortalDto(
                portal.Id,
                portal.ObraId,
                portal.Obra!.Nombre,
                portal.Nombre,
                portal.Observaciones,
                portal.Manos.Count,
                portal.Manos.SelectMany(mano => mano.Viviendas).Count()))
            .ToListAsync(cancellationToken);

    public Task<PortalDto?> GetPortalDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Portales.AsNoTracking()
            .Where(portal => portal.Id == id)
            .Select(portal => new PortalDto(
                portal.Id,
                portal.ObraId,
                portal.Obra!.Nombre,
                portal.Nombre,
                portal.Observaciones,
                portal.Manos.Count,
                portal.Manos.SelectMany(mano => mano.Viviendas).Count()))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Portal?> GetPortalTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Portales.SingleOrDefaultAsync(portal => portal.Id == id, cancellationToken);

    public Task<bool> PortalExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Portales.AnyAsync(portal => portal.Id == id, cancellationToken);

    public async Task AddPortalAsync(Portal portal, CancellationToken cancellationToken)
    {
        await dbContext.Portales.AddAsync(portal, cancellationToken);
    }

    public Task RemovePortalAsync(Portal portal)
    {
        dbContext.Portales.Remove(portal);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ManoDto>> GetManosByPortalAsync(Guid portalId, CancellationToken cancellationToken) =>
        await dbContext.Manos.AsNoTracking()
            .Where(mano => mano.PortalId == portalId)
            .OrderBy(mano => mano.Nombre)
            .Select(mano => new ManoDto(
                mano.Id,
                mano.PortalId,
                mano.Portal!.Nombre,
                mano.Nombre,
                mano.NumeroHabitacionesPredeterminado,
                mano.Viviendas.Count))
            .ToListAsync(cancellationToken);

    public Task<ManoDto?> GetManoDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Manos.AsNoTracking()
            .Where(mano => mano.Id == id)
            .Select(mano => new ManoDto(
                mano.Id,
                mano.PortalId,
                mano.Portal!.Nombre,
                mano.Nombre,
                mano.NumeroHabitacionesPredeterminado,
                mano.Viviendas.Count))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Mano?> GetManoTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Manos.SingleOrDefaultAsync(mano => mano.Id == id, cancellationToken);

    public Task<bool> ManoExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Manos.AnyAsync(mano => mano.Id == id, cancellationToken);

    public async Task AddManoAsync(Mano mano, CancellationToken cancellationToken)
    {
        await dbContext.Manos.AddAsync(mano, cancellationToken);
    }

    public Task RemoveManoAsync(Mano mano)
    {
        dbContext.Manos.Remove(mano);
        return Task.CompletedTask;
    }

    public Task<PagedResult<ViviendaDto>> GetViviendasByObraAsync(Guid obraId, ViviendaFilters filters,
        CancellationToken cancellationToken) =>
        GetViviendasPageAsync(dbContext.Viviendas.AsNoTracking()
            .Where(vivienda => vivienda.Mano!.Portal!.ObraId == obraId), filters, cancellationToken);

    public Task<PagedResult<ViviendaDto>> GetViviendasByPortalAsync(Guid portalId, ViviendaFilters filters,
        CancellationToken cancellationToken) =>
        GetViviendasPageAsync(dbContext.Viviendas.AsNoTracking()
            .Where(vivienda => vivienda.Mano!.PortalId == portalId), filters, cancellationToken);

    public Task<PagedResult<ViviendaDto>> GetViviendasByManoAsync(Guid manoId, ViviendaFilters filters,
        CancellationToken cancellationToken) =>
        GetViviendasPageAsync(dbContext.Viviendas.AsNoTracking()
            .Where(vivienda => vivienda.ManoId == manoId), filters, cancellationToken);

    public Task<ViviendaDto?> GetViviendaDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Viviendas.AsNoTracking()
            .Where(vivienda => vivienda.Id == id)
            .Select(vivienda => new ViviendaDto(
                vivienda.Id,
                vivienda.Mano!.Portal!.ObraId,
                vivienda.Mano.Portal.Obra!.Nombre,
                vivienda.Mano.PortalId,
                vivienda.Mano.Portal.Nombre,
                vivienda.ManoId,
                vivienda.Mano.Nombre,
                vivienda.Planta,
                vivienda.Puerta,
                vivienda.Estado,
                vivienda.Observaciones,
                vivienda.Habitaciones.Count))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Vivienda?> GetViviendaTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Viviendas.Include(vivienda => vivienda.Habitaciones)
            .ThenInclude(habitacion => habitacion.TipoHabitacion)
            .SingleOrDefaultAsync(vivienda => vivienda.Id == id, cancellationToken);

    public Task<bool> ViviendaExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Viviendas.AnyAsync(vivienda => vivienda.Id == id, cancellationToken);

    public async Task AddViviendaAsync(Vivienda vivienda, CancellationToken cancellationToken)
    {
        await dbContext.Viviendas.AddAsync(vivienda, cancellationToken);
    }

    public Task RemoveViviendaAsync(Vivienda vivienda)
    {
        dbContext.Viviendas.Remove(vivienda);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<HabitacionDto>> GetHabitacionesAsync(Guid viviendaId, CancellationToken cancellationToken) =>
        await dbContext.Habitaciones.AsNoTracking()
            .Where(habitacion => habitacion.ViviendaId == viviendaId)
            .OrderBy(habitacion => habitacion.Nombre)
            .Select(habitacion => new HabitacionDto(habitacion.Id, habitacion.ViviendaId, habitacion.Nombre,
                habitacion.TipoHabitacionId,
                habitacion.TipoHabitacion == null ? null : habitacion.TipoHabitacion.Nombre))
            .ToListAsync(cancellationToken);

    public void AddHabitaciones(IEnumerable<Habitacion> habitaciones) =>
        dbContext.Habitaciones.AddRange(habitaciones);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private static async Task<PagedResult<ViviendaDto>> GetViviendasPageAsync(IQueryable<Vivienda> query,
        ViviendaFilters filters, CancellationToken cancellationToken)
    {
        var search = filters.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var planta = int.TryParse(search, out var floor) ? floor : (int?)null;
            query = query.Where(vivienda => vivienda.Puerta.Contains(search)
                    || vivienda.Mano!.Nombre.Contains(search)
                    || vivienda.Mano.Portal!.Nombre.Contains(search)
                    || vivienda.Mano.Portal.Obra!.Nombre.Contains(search)
                    || (planta.HasValue && vivienda.Planta == planta.Value));
        }

        if (filters.Estado.HasValue)
        {
            query = query.Where(vivienda => vivienda.Estado == filters.Estado.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(vivienda => vivienda.Mano!.Portal!.Nombre)
            .ThenBy(vivienda => vivienda.Planta)
            .ThenBy(vivienda => vivienda.Puerta)
            .Skip((filters.Page - 1) * filters.PageSize)
            .Take(filters.PageSize)
            .Select(vivienda => new ViviendaDto(
                vivienda.Id,
                vivienda.Mano!.Portal!.ObraId,
                vivienda.Mano.Portal.Obra!.Nombre,
                vivienda.Mano.PortalId,
                vivienda.Mano.Portal.Nombre,
                vivienda.ManoId,
                vivienda.Mano.Nombre,
                vivienda.Planta,
                vivienda.Puerta,
                vivienda.Estado,
                vivienda.Observaciones,
                vivienda.Habitaciones.Count))
            .ToListAsync(cancellationToken);

        return new PagedResult<ViviendaDto>(items, filters.Page, filters.PageSize, totalCount);
    }

}