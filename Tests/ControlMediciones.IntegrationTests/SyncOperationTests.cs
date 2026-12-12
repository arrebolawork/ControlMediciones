using ControlMediciones.Application.Inspections;
using ControlMediciones.Domain;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.IntegrationTests;

public sealed class SyncOperationTests
{
    [Fact]
    public async Task ReplayedOperationIsIdempotentAndStaleRevisionReturnsConflict()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var obra = new Obra("Obra sync");
        var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal S", "Mano S", 1);
        var vivienda = new Vivienda(hierarchy.Mano.Id, "A");
        vivienda.EstablecerHabitaciones(["General"]);
        var point = new PuntoMedicion("GEN-SYNC", "Caudal", TipoPuntoMedicion.Admision, "l/s");
        var version = new VersionNormativa("RITE-SYNC", "Norma sync", new DateOnly(2026, 1, 1));
        var inspection = new Inspeccion(Guid.NewGuid(), vivienda.Id, "tecnico-1", new DateOnly(2026, 4, 1),
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        var measurement = new Medicion(inspection.Id, null, point.Id, point.Codigo, point.Nombre, point.Tipo,
            version.Codigo, 10m, point.Unidad, obligatoria: true);
        inspection.AgregarMedicion(measurement);
        dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
            vivienda, point, version, inspection);
        await dbContext.SaveChangesAsync();

        var repository = new InspectionRepository(dbContext);
        var handler = new SincronizarMedicionCommandHandler(repository);
        var operationId = Guid.NewGuid();
        var command = new SincronizarMedicionCommand(operationId, inspection.Id, measurement.Id, 0,
            15m, "Registrada sin conexión", "tecnico-1");

        var applied = await handler.Handle(command, CancellationToken.None);
        var replay = await handler.Handle(command, CancellationToken.None);
        var stale = await handler.Handle(command with { OperationId = Guid.NewGuid(), Valor = 2m },
            CancellationToken.None);

        Assert.Equal(ResultadoSincronizacion.Aplicada, applied.Resultado);
        Assert.Equal(1, applied.RevisionActual);
        Assert.Equal(ResultadoSincronizacion.Repetida, replay.Resultado);
        Assert.Equal(1, replay.RevisionActual);
        Assert.Equal(ResultadoSincronizacion.Conflicto, stale.Resultado);
        Assert.Equal(1, stale.RevisionActual);
        Assert.Equal(1, await dbContext.OperacionesSincronizacion.CountAsync());
        Assert.Equal(15m, (await repository.GetInspeccionDtoAsync(inspection.Id, CancellationToken.None))!
            .Mediciones.Single().Valor);
    }
}