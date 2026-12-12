using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.IntegrationTests;

public sealed class InspectionRepositoryTests
{
    [Fact]
    public async Task InspectionCapturesRulesAndEvaluatesCompletenessAndAuditHistory()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var obra = new Obra("Obra normativa");
        var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal 1", "Mano A", 1, 2);
        var vivienda = new Vivienda(hierarchy.Mano.Id, "A");
        vivienda.EstablecerHabitaciones(["Baño", "Dormitorio"]);
        var point = new PuntoMedicion("ADM-01", "Caudal de admisión", TipoPuntoMedicion.Admision, "l/s");
        var secondPoint = new PuntoMedicion("EXT-01", "Caudal de extracción", TipoPuntoMedicion.Extraccion, "l/s");
        var version = new VersionNormativa("RITE-2026.1", "Reglamento 2026", new DateOnly(2026, 1, 1));
        var rule = new ReglaNormativa(version.Id, point.Id, 10m, "l/s", obligatoria: true);
        var secondRule = new ReglaNormativa(version.Id, secondPoint.Id, 10m, "l/s", obligatoria: true);
        version.AgregarRegla(rule);
        version.AgregarRegla(secondRule);
        version.Activar();
        dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
            vivienda, point, secondPoint, version);
        await dbContext.SaveChangesAsync();

        var residential = new ResidentialRepository(dbContext);
        var normativa = new NormativaRepository(dbContext);
        var inspections = new InspectionRepository(dbContext);
        var cancellationToken = CancellationToken.None;
        var created = await new CreateInspeccionCommandHandler(residential, normativa, inspections).Handle(
            new CreateInspeccionCommand(vivienda.Id, new DateOnly(2026, 6, 1), "tecnico-1"), cancellationToken);

        Assert.NotNull(created);
        Assert.Equal(EstadoInspeccion.Incompleta, created.Estado);
        Assert.Equal(2, created.Mediciones.Count);
        Assert.All(created.Mediciones, measurement =>
        {
            Assert.Null(measurement.HabitacionId);
            Assert.Equal(10m, measurement.MinimoAplicado);
            Assert.Equal("l/s", measurement.UnidadAplicada);
            Assert.Equal("RITE-2026.1", measurement.VersionNormativa);
        });

        rule.Actualizar(20m, "l/s", obligatoria: true);
        await dbContext.SaveChangesAsync();
        var updateHandler = new UpdateMedicionCommandHandler(inspections);
        var first = await updateHandler.Handle(new UpdateMedicionCommand(created.Mediciones[0].Id,
            15m, null, "tecnico-1"), cancellationToken);
        Assert.Equal(EstadoInspeccion.Incompleta, first!.Estado);

        var second = await updateHandler.Handle(new UpdateMedicionCommand(created.Mediciones[1].Id,
            9m, "Valor bajo", "tecnico-1"), cancellationToken);
        Assert.Equal(EstadoInspeccion.Desfavorable, second!.Estado);
        Assert.All(second.Mediciones, measurement => Assert.Equal(10m, measurement.MinimoAplicado));

        var corrected = await updateHandler.Handle(new UpdateMedicionCommand(created.Mediciones[1].Id,
            12m, "Repetición", "tecnico-1"), cancellationToken);
        Assert.Equal(EstadoInspeccion.Favorable, corrected!.Estado);

        var audit = await inspections.GetAuditoriaAsync(created.Id, cancellationToken);
        Assert.NotNull(audit);
        Assert.Contains(audit, entry => entry.Field == "Valor" && entry.OldValue == "9" && entry.NewValue == "12");
        Assert.Contains(audit, entry => entry.Field == "Estado"
            && entry.OldValue == nameof(EstadoInspeccion.Desfavorable)
            && entry.NewValue == nameof(EstadoInspeccion.Favorable));
    }

    [Fact]
    public async Task InspectionAppliesPointsOnlyToTheirConfiguredRoomTypes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var obra = new Obra("Obra por tipo");
        var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal B", "Mano B", 1, 2);
        var vivienda = new Vivienda(hierarchy.Mano.Id, "A");
        var dormitorio = new TipoHabitacion("DORM", "Dormitorio");
        var baño = new TipoHabitacion("BANO", "Baño");
        vivienda.EstablecerHabitaciones([
            new ConfiguracionHabitacion("Dormitorio 1", dormitorio.Id),
            new ConfiguracionHabitacion("Baño 1", baño.Id)
        ]);
        var puntoDormitorio = new PuntoMedicion("ADM-D", "Admisión dormitorio", TipoPuntoMedicion.Admision,
            "l/s", dormitorio.Id);
        var puntoBaño = new PuntoMedicion("EXT-B", "Extracción baño", TipoPuntoMedicion.Extraccion,
            "l/s", baño.Id);
        var version = new VersionNormativa("RITE-TIPOS", "Normativa por tipo", new DateOnly(2026, 1, 1));
        version.AgregarRegla(new ReglaNormativa(version.Id, puntoDormitorio.Id, 10m, "l/s", true));
        version.AgregarRegla(new ReglaNormativa(version.Id, puntoBaño.Id, 8m, "l/s", true));
        version.Activar();
        dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
            vivienda, dormitorio, baño, puntoDormitorio, puntoBaño, version);
        await dbContext.SaveChangesAsync();

        var inspections = new InspectionRepository(dbContext);
        var created = await new CreateInspeccionCommandHandler(
            new ResidentialRepository(dbContext), new NormativaRepository(dbContext), inspections)
            .Handle(new CreateInspeccionCommand(vivienda.Id, new DateOnly(2026, 7, 1), "tecnico-1"),
                CancellationToken.None);

        Assert.NotNull(created);
        Assert.Equal(2, created.Mediciones.Count);
        Assert.Contains(created.Mediciones, measurement => measurement.HabitacionNombre == "Dormitorio 1"
            && measurement.CodigoPunto == "ADM-D");
        Assert.Contains(created.Mediciones, measurement => measurement.HabitacionNombre == "Baño 1"
            && measurement.CodigoPunto == "EXT-B");
    }
}