using ControlMediciones.Application.Inspections;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class NormativaRepository(ControlMedicionesDbContext dbContext) : INormativaRepository
{
    public async Task<IReadOnlyList<TipoHabitacionDto>> GetTiposHabitacionAsync(CancellationToken cancellationToken) =>
        await dbContext.TiposHabitacion.AsNoTracking()
            .OrderBy(tipo => tipo.Nombre)
            .Select(tipo => new TipoHabitacionDto(tipo.Id, tipo.Codigo, tipo.Nombre, tipo.Activo))
            .ToListAsync(cancellationToken);

    public Task<TipoHabitacionDto?> GetTipoHabitacionDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.TiposHabitacion.AsNoTracking()
            .Where(tipo => tipo.Id == id)
            .Select(tipo => new TipoHabitacionDto(tipo.Id, tipo.Codigo, tipo.Nombre, tipo.Activo))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<TipoHabitacion?> GetTipoHabitacionTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.TiposHabitacion.SingleOrDefaultAsync(tipo => tipo.Id == id, cancellationToken);

    public async Task AddTipoHabitacionAsync(TipoHabitacion tipo, CancellationToken cancellationToken)
    {
        await dbContext.TiposHabitacion.AddAsync(tipo, cancellationToken);
    }

    public Task<PuntoMedicionDto?> GetPuntoMedicionDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.PuntosMedicion.AsNoTracking()
            .Where(punto => punto.Id == id)
            .Select(punto => new PuntoMedicionDto(punto.Id, punto.Codigo, punto.Nombre, punto.Tipo,
                punto.Unidad, punto.TipoHabitacionId, punto.TipoHabitacion!.Nombre, punto.Activo))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PuntoMedicionDto>> GetPuntosMedicionAsync(CancellationToken cancellationToken) =>
        await dbContext.PuntosMedicion.AsNoTracking()
            .OrderBy(punto => punto.Codigo)
            .Select(punto => new PuntoMedicionDto(punto.Id, punto.Codigo, punto.Nombre, punto.Tipo,
                punto.Unidad, punto.TipoHabitacionId, punto.TipoHabitacion == null ? null : punto.TipoHabitacion.Nombre,
                punto.Activo))
            .ToListAsync(cancellationToken);

    public Task<PuntoMedicion?> GetPuntoMedicionTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.PuntosMedicion.SingleOrDefaultAsync(punto => punto.Id == id, cancellationToken);

    public async Task AddPuntoMedicionAsync(PuntoMedicion punto, CancellationToken cancellationToken)
    {
        await dbContext.PuntosMedicion.AddAsync(punto, cancellationToken);
    }

    public async Task AddReglaNormativaAsync(ReglaNormativa regla, CancellationToken cancellationToken)
    {
        await dbContext.ReglasNormativa.AddAsync(regla, cancellationToken);
    }

    public Task<ReglaNormativa?> GetReglaNormativaTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.ReglasNormativa.Include(regla => regla.VersionNormativa)
            .SingleOrDefaultAsync(regla => regla.Id == id, cancellationToken);

    public async Task<IReadOnlyList<VersionNormativaDto>> GetVersionesNormativaAsync(CancellationToken cancellationToken) =>
        await dbContext.VersionesNormativa.AsNoTracking()
            .OrderByDescending(version => version.VigenteDesde)
            .ThenBy(version => version.Codigo)
            .Select(version => new VersionNormativaDto(version.Id, version.Codigo, version.Nombre,
                version.VigenteDesde, version.VigenteHasta, version.Estado, version.Reglas.Count))
            .ToListAsync(cancellationToken);

    public Task<VersionNormativaDto?> GetVersionNormativaDtoAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.VersionesNormativa.AsNoTracking()
            .Where(version => version.Id == id)
            .Select(version => new VersionNormativaDto(version.Id, version.Codigo, version.Nombre,
                version.VigenteDesde, version.VigenteHasta, version.Estado, version.Reglas.Count))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<VersionNormativa?> GetVersionNormativaTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.VersionesNormativa.Include(version => version.Reglas)
            .SingleOrDefaultAsync(version => version.Id == id, cancellationToken);

    public Task<VersionNormativa?> GetVersionNormativaAplicableAsync(DateOnly fecha,
        CancellationToken cancellationToken) =>
        dbContext.VersionesNormativa.AsNoTracking()
            .Where(version => version.Estado == EstadoVersionNormativa.Vigente
                && version.VigenteDesde <= fecha
                && (!version.VigenteHasta.HasValue || version.VigenteHasta.Value >= fecha))
            .Include(version => version.Reglas)
                .ThenInclude(regla => regla.PuntoMedicion)
                    .ThenInclude(punto => punto!.TipoHabitacion)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> ExisteCodigoVersionNormativaAsync(string codigo, Guid? excludingId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = codigo.Trim().ToUpperInvariant();
        return dbContext.VersionesNormativa.AnyAsync(version => version.Codigo == normalizedCode
            && (!excludingId.HasValue || version.Id != excludingId.Value), cancellationToken);
    }

    public async Task AddVersionNormativaAsync(VersionNormativa version, CancellationToken cancellationToken)
    {
        await dbContext.VersionesNormativa.AddAsync(version, cancellationToken);
    }

    public async Task<IReadOnlyList<ReglaNormativaDto>?> GetReglasVersionAsync(Guid versionId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.VersionesNormativa.AnyAsync(version => version.Id == versionId, cancellationToken))
        {
            return null;
        }

        return await dbContext.ReglasNormativa.AsNoTracking()
            .Where(regla => regla.VersionNormativaId == versionId)
            .OrderBy(regla => regla.PuntoMedicion!.Codigo)
            .Select(regla => new ReglaNormativaDto(regla.Id, regla.VersionNormativaId,
                regla.PuntoMedicionId, regla.PuntoMedicion!.Codigo, regla.PuntoMedicion.Nombre,
                regla.Minimo, regla.Unidad, regla.Obligatoria))
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}