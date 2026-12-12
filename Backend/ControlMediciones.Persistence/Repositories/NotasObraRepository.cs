using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class NotasObraRepository(ControlMedicionesDbContext dbContext) : INotasObraRepository
{
    public async Task<IReadOnlyList<NotaObraDto>?> GetByObraAsync(Guid obraId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Obras.AnyAsync(obra => obra.Id == obraId, cancellationToken))
        {
            return null;
        }

        var notas = await dbContext.NotasObra.AsNoTracking()
            .Where(nota => nota.ObraId == obraId)
            .ToListAsync(cancellationToken);

        return notas
            .OrderByDescending(nota => nota.CreatedAtUtc)
            .ThenByDescending(nota => nota.Id)
            .Select(nota => new NotaObraDto(nota.Id, nota.ObraId, nota.Autor, nota.Contenido, nota.CreatedAtUtc))
            .ToArray();
    }

    public async Task<NotaObraDto?> CreateAsync(Guid obraId, string autorId, string autor, string contenido,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Obras.AnyAsync(obra => obra.Id == obraId, cancellationToken))
        {
            return null;
        }

        var nota = new NotaObra(obraId, autorId, autor, contenido);
        await dbContext.NotasObra.AddAsync(nota, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new NotaObraDto(nota.Id, nota.ObraId, nota.Autor, nota.Contenido, nota.CreatedAtUtc);
    }
}