using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Repositories;
using FluentValidation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.IntegrationTests;

public sealed class ObraEstructuraTests
{
    [Fact]
    public async Task PreviewAndCreationEstimateAndPersistTheCompleteHierarchy()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var bathroom = new TipoHabitacion("BANO", "Baño");
        var bedroom = new TipoHabitacion("DORM", "Dormitorio");
        var kitchen = new TipoHabitacion("COC", "Cocina");
        var workDate = new DateOnly(2026, 6, 1);
        var version = new VersionNormativa("RITE-ESTRUCTURA", "Normativa de estructura", workDate);
        var generalOne = new PuntoMedicion("GEN-1", "General 1", TipoPuntoMedicion.Admision, "l/s");
        var generalTwo = new PuntoMedicion("GEN-2", "General 2", TipoPuntoMedicion.Admision, "l/s");
        var bathroomPoint = new PuntoMedicion("BANO-1", "Baño", TipoPuntoMedicion.Admision, "l/s", bathroom.Id);
        var bedroomPoint = new PuntoMedicion("DORM-1", "Dormitorio", TipoPuntoMedicion.Admision, "l/s", bedroom.Id);
        var kitchenPoint = new PuntoMedicion("COC-1", "Cocina", TipoPuntoMedicion.Admision, "l/s", kitchen.Id);
        version.AgregarRegla(new ReglaNormativa(version.Id, generalOne.Id, 10m, "l/s", true));
        version.AgregarRegla(new ReglaNormativa(version.Id, generalTwo.Id, 10m, "l/s", true));
        version.AgregarRegla(new ReglaNormativa(version.Id, bathroomPoint.Id, 10m, "l/s", true));
        version.AgregarRegla(new ReglaNormativa(version.Id, bedroomPoint.Id, 10m, "l/s", true));
        version.AgregarRegla(new ReglaNormativa(version.Id, kitchenPoint.Id, 10m, "l/s", true));
        version.Activar();
        dbContext.AddRange(bathroom, bedroom, kitchen, version, generalOne, generalTwo, bathroomPoint,
            bedroomPoint, kitchenPoint);
        await dbContext.SaveChangesAsync();

        var structure = CreateExample(bathroom.Id, bedroom.Id, kitchen.Id, workDate);
        var normativa = new NormativaRepository(dbContext);
        var preview = await new PrevisualizarObraConEstructuraQueryHandler(normativa).Handle(
            new PrevisualizarObraConEstructuraQuery(structure), CancellationToken.None);

        Assert.Equal(1, preview.PortalCount);
        Assert.Equal(1, preview.EscaleraCount);
        Assert.Equal(7, preview.PlantaCount);
        Assert.Equal(28, preview.ManoCount);
        Assert.Equal(28, preview.ViviendaCount);
        Assert.Equal(70, preview.HabitacionCount);
        Assert.Equal(126, preview.PuntosMedicionEstimados);
        Assert.Equal(version.Codigo, preview.VersionNormativaCodigo);

        var obras = new ObrasRepository(dbContext);
        var handler = new CrearObraConEstructuraCommandHandler(new ObraEstructuraRepository(dbContext), obras,
            normativa);
        var created = await handler.Handle(new CrearObraConEstructuraCommand(structure), CancellationToken.None);

        Assert.Equal(28, created.ViviendaCount);
        Assert.Equal(1, await dbContext.Obras.CountAsync());
        Assert.Equal(1, await dbContext.Portales.CountAsync());
        Assert.Equal(1, await dbContext.Escaleras.CountAsync());
        Assert.Equal(7, await dbContext.Plantas.CountAsync());
        Assert.Equal(28, await dbContext.Manos.CountAsync());
        Assert.Equal(28, await dbContext.Viviendas.CountAsync());
        Assert.Equal(70, await dbContext.Habitaciones.CountAsync());
        Assert.Equal(70, await dbContext.ComposicionesHabitacionesMano.CountAsync());
        Assert.Empty(await dbContext.Inspecciones.ToListAsync());
    }

    [Fact]
    public async Task PreviewReportsUnavailableEstimateWhenNoNormativeVersionApplies()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var type = new TipoHabitacion("BANO", "Baño");
        await dbContext.TiposHabitacion.AddAsync(type);
        await dbContext.SaveChangesAsync();

        var structure = CreateExample(type.Id, type.Id, type.Id, new DateOnly(2035, 1, 1));
        var preview = await new PrevisualizarObraConEstructuraQueryHandler(new NormativaRepository(dbContext)).Handle(
            new PrevisualizarObraConEstructuraQuery(structure), CancellationToken.None);

        Assert.False(preview.EstimacionDisponible);
        Assert.Null(preview.VersionNormativaCodigo);
        Assert.Null(preview.PuntosMedicionEstimados);
    }

    [Fact]
    public async Task CreationRejectsInactiveRoomTypesBeforePersistingAnyWork()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var type = new TipoHabitacion("BANO", "Baño");
        type.Actualizar(type.Codigo, type.Nombre, false);
        await dbContext.TiposHabitacion.AddAsync(type);
        await dbContext.SaveChangesAsync();
        var structure = CreateExample(type.Id, type.Id, type.Id, new DateOnly(2026, 6, 1));
        var normativa = new NormativaRepository(dbContext);
        var handler = new CrearObraConEstructuraCommandHandler(new ObraEstructuraRepository(dbContext),
            new ObrasRepository(dbContext), normativa);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new CrearObraConEstructuraCommand(structure), CancellationToken.None));

        Assert.Equal(0, await dbContext.Obras.CountAsync());
    }

    [Fact]
    public async Task StructureRepositoryRollsBackWorkWhenAnyNestedRecordFails()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using (var dbContext = new ControlMedicionesDbContext(options))
        {
            await dbContext.Database.EnsureCreatedAsync();
            var obra = new Obra("Obra con estructura duplicada");
            obra.Portales.Add(new Portal(obra.Id, "Portal duplicado"));
            obra.Portales.Add(new Portal(obra.Id, "Portal duplicado"));

            await Assert.ThrowsAsync<DbUpdateException>(() =>
                new ObraEstructuraRepository(dbContext).CrearAsync(obra, CancellationToken.None));
        }

        await using var verificationContext = new ControlMedicionesDbContext(options);
        Assert.Equal(0, await verificationContext.Obras.CountAsync());
        Assert.Equal(0, await verificationContext.Portales.CountAsync());
    }

    private static CrearObraConEstructuraInput CreateExample(Guid bathroomId, Guid bedroomId, Guid kitchenId,
        DateOnly fechaInicio)
    {
        var plantas = Enumerable.Range(1, 7)
            .Select(numero => new PlantaEstructuraInput(numero,
            [
                new ManoEstructuraInput("A", [new ComposicionHabitacionInput(bathroomId, 1),
                    new ComposicionHabitacionInput(bedroomId, 1)]),
                new ManoEstructuraInput("B", [new ComposicionHabitacionInput(bathroomId, 1),
                    new ComposicionHabitacionInput(bedroomId, 1)]),
                new ManoEstructuraInput("C", [new ComposicionHabitacionInput(bathroomId, 1),
                    new ComposicionHabitacionInput(bedroomId, 1), new ComposicionHabitacionInput(kitchenId, 1)]),
                new ManoEstructuraInput("D", [new ComposicionHabitacionInput(bathroomId, 1),
                    new ComposicionHabitacionInput(bedroomId, 1), new ComposicionHabitacionInput(kitchenId, 1)])
            ])).ToArray();
        return new CrearObraConEstructuraInput("Obra completa", "Cliente", "Calle 1", fechaInicio, null, null,
        [new PortalEstructuraInput("Portal 1", null,
            [new EscaleraEstructuraInput("Escalera 1", plantas)])]);
    }

}