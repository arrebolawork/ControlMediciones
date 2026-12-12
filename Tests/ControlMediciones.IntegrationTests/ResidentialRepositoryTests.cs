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
        Assert.Equal(portal!.Id, page.Items[0].PortalId);
        Assert.Equal("Escalera 1", page.Items[0].EscaleraNombre);
        Assert.NotEqual(Guid.Empty, page.Items[0].PlantaId);

        var handPage = await new GetViviendasByManoQueryHandler(residential).Handle(
            new GetViviendasByManoQuery(page.Items[0].ManoId, null, null, 1, 10), cancellationToken);
        Assert.NotNull(handPage);
        Assert.Equal(1, handPage.TotalCount);
        Assert.Equal(vivienda.Id, handPage.Items[0].Id);
        var manoDetails = await new GetManoQueryHandler(residential).Handle(
            new GetManoQuery(page.Items[0].ManoId), cancellationToken);
        Assert.NotNull(manoDetails);
        Assert.Equal(2, manoDetails.PlantaNumero);
        Assert.Equal(page.Items[0].EscaleraId, manoDetails.EscaleraId);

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
        var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal A", "Mano A", 1);
        var firstDwelling = new Vivienda(hierarchy.Mano.Id, "A");
        var duplicateDwelling = new Vivienda(hierarchy.Mano.Id, "A");
        dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
            firstDwelling, duplicateDwelling);

        await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task ChecklistPersistsCompletionIndependentlyForEachDwelling()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using (var dbContext = new ControlMedicionesDbContext(options))
        {
            await dbContext.Database.EnsureCreatedAsync();
            var obra = new Obra("Obra checklist");
            var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal checklist", "Mano checklist", 1);
            var vivienda = new Vivienda(hierarchy.Mano.Id, "A");
            var otraVivienda = new Vivienda(hierarchy.Mano.Id, "B");
            dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
                vivienda, otraVivienda);
            await dbContext.SaveChangesAsync();

            var repository = new PuestaMarchaRepository(dbContext);
            var handler = new GetChecklistPuestaMarchaQueryHandler(repository);
            var checklist = await handler.Handle(new GetChecklistPuestaMarchaQuery(vivienda.Id),
                CancellationToken.None);

            Assert.NotNull(checklist);
            Assert.Equal(8, checklist.Count);
            Assert.All(checklist, tarea => Assert.False(tarea.Completada));

            var clave = CatalogoPuestaMarcha.Tareas[0].Clave;
            var updated = await new ActualizarTareaPuestaMarchaCommandHandler(repository).Handle(
                new ActualizarTareaPuestaMarchaCommand(vivienda.Id, clave, true), CancellationToken.None);
            Assert.True(updated);

            await using var reloadedContext = new ControlMedicionesDbContext(options);
            var reloadedRepository = new PuestaMarchaRepository(reloadedContext);
            var updatedChecklist = await new GetChecklistPuestaMarchaQueryHandler(reloadedRepository).Handle(
                new GetChecklistPuestaMarchaQuery(vivienda.Id), CancellationToken.None);
            var separateChecklist = await new GetChecklistPuestaMarchaQueryHandler(reloadedRepository).Handle(
                new GetChecklistPuestaMarchaQuery(otraVivienda.Id), CancellationToken.None);

            Assert.NotNull(updatedChecklist);
            Assert.True(updatedChecklist.Single(tarea => tarea.Clave == clave).Completada);
            Assert.NotNull(separateChecklist);
            Assert.All(separateChecklist, tarea => Assert.False(tarea.Completada));
            Assert.Null(await reloadedRepository.GetEstadosAsync(Guid.NewGuid(), CancellationToken.None));
            Assert.False(await reloadedRepository.ActualizarEstadoAsync(Guid.NewGuid(), clave, true,
                CancellationToken.None));
        }
    }

    [Fact]
    public async Task ChecklistRejectsUnknownTaskKeys()
    {
        var validator = new ActualizarTareaPuestaMarchaCommandValidator();

        var result = await validator.ValidateAsync(
            new ActualizarTareaPuestaMarchaCommand(Guid.NewGuid(), "tarea-desconocida", true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ActualizarTareaPuestaMarchaCommand.Clave));
    }

    [Fact]
    public async Task WorkNotesKeepAuthorAndHistoryIndependentFromWorkObservations()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var obra = new Obra("Obra con notas", observaciones: "Observación actual");
        dbContext.Obras.Add(obra);
        await dbContext.SaveChangesAsync();

        var repository = new NotasObraRepository(dbContext);
        var handler = new CrearNotaObraCommandHandler(repository);
        var primeraNota = await handler.Handle(
            new CrearNotaObraCommand(obra.Id, "usuario-1", "Ana", "Primera nota"), CancellationToken.None);
        var segundaNota = await handler.Handle(
            new CrearNotaObraCommand(obra.Id, "usuario-2", "Luis", "Segunda nota"), CancellationToken.None);

        obra.Actualizar(obra.Nombre, obra.Cliente, obra.Direccion, obra.FechaInicio, obra.FechaLimiteEntrega,
            EstadoObra.EnCurso, "Observación actualizada");
        await dbContext.SaveChangesAsync();

        var notas = await new GetNotasObraQueryHandler(repository).Handle(
            new GetNotasObraQuery(obra.Id), CancellationToken.None);

        Assert.NotNull(primeraNota);
        Assert.NotNull(segundaNota);
        Assert.NotNull(notas);
        Assert.Equal(2, notas.Count);
        Assert.Equal(notas.OrderByDescending(nota => nota.FechaUtc).ThenByDescending(nota => nota.Id)
            .Select(nota => nota.Id), notas.Select(nota => nota.Id));
        Assert.Contains(notas, nota => nota.Contenido == "Primera nota" && nota.Autor == "Ana");
        Assert.Contains(notas, nota => nota.Contenido == "Segunda nota" && nota.Autor == "Luis");
        Assert.All(notas, nota => Assert.Equal(TimeSpan.Zero, nota.FechaUtc.Offset));
        Assert.Equal("Observación actualizada", obra.Observaciones);
        Assert.Equal(2, await dbContext.NotasObra.CountAsync(nota => nota.ObraId == obra.Id));
        Assert.Contains("usuario-1", await dbContext.NotasObra.AsNoTracking()
            .Select(nota => nota.AutorId).ToArrayAsync());
        Assert.Null(await repository.GetByObraAsync(Guid.NewGuid(), CancellationToken.None));
    }
}