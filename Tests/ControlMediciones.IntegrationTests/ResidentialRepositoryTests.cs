using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.IntegrationTests;

public sealed class ResidentialRepositoryTests
{
    [Fact]
    public async Task CommandsPersistHierarchyAndInheritRoomConfiguration()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var obras = new ObrasRepository(dbContext);
        var residential = new ResidentialRepository(dbContext);
        var normativa = new NormativaRepository(dbContext);
        var cancellationToken = CancellationToken.None;
        var obra = await new CreateObraCommandHandler(obras).Handle(
            new CreateObraCommand("Reforma Norte", "Acme", "Calle Mayor 10",
                new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), null), cancellationToken);
        var portal = await new CreatePortalCommandHandler(obras, residential).Handle(
            new CreatePortalCommand(obra.Id, "Portal A", null), cancellationToken);
        var mano = await new CreateManoCommandHandler(residential).Handle(
            new CreateManoCommand(portal!.Id, "Mano derecha", 3), cancellationToken);
        var vivienda = await new CreateViviendaCommandHandler(residential).Handle(
            new CreateViviendaCommand(mano!.Id, 2, "A", null), cancellationToken);

        Assert.NotNull(vivienda);
        var initialRooms = await new GetHabitacionesQueryHandler(residential).Handle(
            new GetHabitacionesQuery(vivienda!.Id), cancellationToken);
        Assert.NotNull(initialRooms);
        Assert.Equal(new[] { "Habitación 1", "Habitación 2", "Habitación 3" },
            initialRooms.Select(room => room.Nombre).ToArray());

        var updatedRooms = await new UpdateHabitacionesCommandHandler(residential, normativa).Handle(
            new UpdateHabitacionesCommand(vivienda.Id,
                [new ConfiguracionHabitacion("Cocina", null), new ConfiguracionHabitacion("Salón", null)]),
            cancellationToken);
        Assert.Equal(new[] { "Cocina", "Salón" }, updatedRooms!.Select(room => room.Nombre).ToArray());

        var page = await new GetViviendasByObraQueryHandler(obras, residential).Handle(
            new GetViviendasByObraQuery(obra.Id, "2", EstadoVivienda.Activa, 1, 10), cancellationToken);
        Assert.NotNull(page);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(2, page.Items[0].Planta);
        Assert.Equal(2, page.Items[0].HabitacionCount);

        var handPage = await new GetViviendasByManoQueryHandler(residential).Handle(
            new GetViviendasByManoQuery(mano.Id, null, null, 1, 10), cancellationToken);
        Assert.NotNull(handPage);
        Assert.Equal(1, handPage.TotalCount);
        Assert.Equal(vivienda.Id, handPage.Items[0].Id);

        var worksPage = await new GetObrasQueryHandler(obras).Handle(
            new GetObrasQuery("Reforma", "Acme", EstadoObra.Planificada, 1, 10), cancellationToken);
        Assert.Equal(1, worksPage.TotalCount);
        Assert.Equal(1, worksPage.Items[0].PortalCount);
        Assert.Equal(1, worksPage.Items[0].ViviendaCount);

        var updatedWork = await new UpdateObraCommandHandler(obras).Handle(
            new UpdateObraCommand(obra.Id, "Reforma Norte", "Acme", "Calle Mayor 10",
                new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), EstadoObra.EnCurso, null), cancellationToken);
        Assert.Equal(EstadoObra.EnCurso, updatedWork!.Estado);

        var portalList = await new GetPortalesQueryHandler(obras, residential).Handle(
            new GetPortalesQuery(obra.Id), cancellationToken);
        Assert.NotNull(portalList);
        Assert.Single(portalList);
        Assert.Equal(1, portalList[0].ViviendaCount);
    }

    [Fact]
    public async Task RepositoryEnforcesUniqueDwellingAddress()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var obra = new Obra("Obra Uno");
        var portal = new Portal(obra.Id, "Portal A");
        var mano = new Mano(portal.Id, "Mano A", 1);
        var firstDwelling = new Vivienda(mano.Id, 1, "A");
        var duplicateDwelling = new Vivienda(mano.Id, 1, "A");
        dbContext.AddRange(obra, portal, mano, firstDwelling, duplicateDwelling);

        await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.SaveChangesAsync());
    }
}