using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Repositories;

public sealed class ObraEstructuraRepository(ControlMedicionesDbContext dbContext) : IObraEstructuraRepository
{
    public async Task CrearAsync(Obra obra, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.Obras.AddAsync(obra, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}