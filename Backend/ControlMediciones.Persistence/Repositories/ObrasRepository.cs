using ControlMediciones.Application.Common;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class ObrasRepository(ControlMedicionesDbContext dbContext) : IObrasRepository
{
    public async Task<PagedResult<ObraDto>> GetPageAsync(ObraFilters filters, CancellationToken cancellationToken)
    {
        var query = dbContext.Obras.AsNoTracking().AsQueryable();
        var search = filters.Search?.Trim();
        var client = filters.Cliente?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(obra => obra.Nombre.Contains(search)
                || (obra.Cliente != null && obra.Cliente.Contains(search))
                || (obra.Direccion != null && obra.Direccion.Contains(search)));
        }

        if (!string.IsNullOrEmpty(client))
        {
            query = query.Where(obra => obra.Cliente != null && obra.Cliente.Contains(client));
        }

        if (filters.Estado.HasValue)
        {
            query = query.Where(obra => obra.Estado == filters.Estado.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(obra => obra.FechaLimiteEntrega == null)
            .ThenBy(obra => obra.FechaLimiteEntrega)
            .ThenBy(obra => obra.Nombre)
            .Skip((filters.Page - 1) * filters.PageSize)
            .Take(filters.PageSize)
            .Select(obra => new ObraDto(
                obra.Id,
                obra.Nombre,
                obra.Cliente,
                obra.Direccion,
                obra.FechaInicio,
                obra.FechaLimiteEntrega,
                obra.Estado,
                obra.Observaciones,
                obra.Portales.Count,
                obra.Portales.SelectMany(portal => portal.Escaleras)
                    .SelectMany(escalera => escalera.Plantas).SelectMany(planta => planta.Manos)
                    .SelectMany(mano => mano.Viviendas).Count()))
            .ToListAsync(cancellationToken);

        return new PagedResult<ObraDto>(items, filters.Page, filters.PageSize, totalCount);
    }

    public Task<ObraDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Obras.AsNoTracking()
            .Where(obra => obra.Id == id)
            .Select(obra => new ObraDto(
                obra.Id,
                obra.Nombre,
                obra.Cliente,
                obra.Direccion,
                obra.FechaInicio,
                obra.FechaLimiteEntrega,
                obra.Estado,
                obra.Observaciones,
                obra.Portales.Count,
                obra.Portales.SelectMany(portal => portal.Escaleras)
                    .SelectMany(escalera => escalera.Plantas).SelectMany(planta => planta.Manos)
                    .SelectMany(mano => mano.Viviendas).Count()))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Obra?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Obras.SingleOrDefaultAsync(obra => obra.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Obras.AnyAsync(obra => obra.Id == id, cancellationToken);

    public async Task AddAsync(Obra obra, CancellationToken cancellationToken)
    {
        await dbContext.Obras.AddAsync(obra, cancellationToken);
    }

    public void Remove(Obra obra) => dbContext.Obras.Remove(obra);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

}