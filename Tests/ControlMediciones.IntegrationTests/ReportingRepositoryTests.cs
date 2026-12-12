using ControlMediciones.Application.Reporting;
using ControlMediciones.Domain;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.IntegrationTests;

public sealed class ReportingRepositoryTests
{
    [Fact]
    public async Task DashboardAndReportsSeparatePendingFromLatestInspectionResults()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var start = new DateOnly(2026, 1, 1);
        var activeWork = new Obra("Obra activa", "Cliente A", fechaInicio: start,
            fechaLimiteEntrega: new DateOnly(2026, 1, 15));
        activeWork.Actualizar(activeWork.Nombre, activeWork.Cliente, activeWork.Direccion, start,
            new DateOnly(2026, 1, 15), EstadoObra.EnCurso, null);
        var completedWork = new Obra("Obra finalizada");
        completedWork.Actualizar(completedWork.Nombre, null, null, null, null, EstadoObra.Completada, null);
        var overdueWork = new Obra("Obra vencida", "Cliente B", fechaInicio: start,
            fechaLimiteEntrega: new DateOnly(2026, 1, 9));
        overdueWork.Actualizar(overdueWork.Nombre, overdueWork.Cliente, overdueWork.Direccion, start,
            new DateOnly(2026, 1, 9), EstadoObra.EnCurso, null);

        var portalA = new Portal(activeWork.Id, "Portal A");
        var staircaseA = new Escalera(portalA.Id, "Escalera 1");
        var floorA1 = new Planta(staircaseA.Id, 1);
        var floorA2 = new Planta(staircaseA.Id, 2);
        var floorA3 = new Planta(staircaseA.Id, 3);
        var handA1 = new Mano(floorA1.Id, "Mano A", 1);
        var handA2 = new Mano(floorA2.Id, "Mano A", 1);
        var handA3 = new Mano(floorA3.Id, "Mano A", 1);
        var favorableHome = CreateHome(handA1.Id, "A");
        var pendingHome = CreateHome(handA2.Id, "A");
        var incompleteHome = CreateHome(handA3.Id, "A");
        var portalCompleted = new Portal(completedWork.Id, "Portal C");
        var staircaseCompleted = new Escalera(portalCompleted.Id, "Escalera 1");
        var floorCompleted = new Planta(staircaseCompleted.Id, 1);
        var handCompleted = new Mano(floorCompleted.Id, "Mano C", 1);
        var completedPendingHome = CreateHome(handCompleted.Id, "A");
        var portalOverdue = new Portal(overdueWork.Id, "Portal V");
        var staircaseOverdue = new Escalera(portalOverdue.Id, "Escalera 1");
        var floorOverdue = new Planta(staircaseOverdue.Id, 1);
        var handOverdue = new Mano(floorOverdue.Id, "Mano V", 1);
        var unfavorableHome = CreateHome(handOverdue.Id, "A");

        var version = new VersionNormativa("RITE-REPORT", "Normativa de informes", start);
        var point = new PuntoMedicion("GEN-1", "Caudal general", TipoPuntoMedicion.Admision, "l/s");
        var oldUnfavorable = CreateInspection(favorableHome, version, point, new DateOnly(2026, 1, 5), 4m);
        var latestFavorable = CreateInspection(favorableHome, version, point, new DateOnly(2026, 1, 9), 12m);
        var incomplete = new Inspeccion(Guid.NewGuid(), incompleteHome.Id, "tecnico-1", new DateOnly(2026, 1, 8),
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        var overdueUnfavorable = CreateInspection(unfavorableHome, version, point, new DateOnly(2026, 1, 8), 3m);
        dbContext.AddRange(activeWork, completedWork, overdueWork, portalA, staircaseA, floorA1, floorA2, floorA3,
            handA1, handA2, handA3, favorableHome, pendingHome, incompleteHome, portalCompleted,
            staircaseCompleted, floorCompleted, handCompleted, completedPendingHome, portalOverdue,
            staircaseOverdue, floorOverdue, handOverdue, unfavorableHome, version, point, oldUnfavorable,
            latestFavorable, incomplete, overdueUnfavorable);
        await dbContext.SaveChangesAsync();

        var repository = new ReportingRepository(dbContext);
        var dashboard = await repository.GetDashboardAsync(new DateOnly(2026, 1, 10), 30, CancellationToken.None);

        Assert.Equal(2, dashboard.ObrasActivas);
        Assert.Equal(1, dashboard.ObrasCompletadas);
        Assert.Equal(2, dashboard.ViviendasPendientes);
        Assert.Equal(1, dashboard.ViviendasFavorables);
        Assert.Equal(1, dashboard.ViviendasDesfavorables);
        Assert.Equal(1, dashboard.InspeccionesIncompletas);
        Assert.Equal(1, dashboard.ObrasProximasAVencer);
        Assert.Equal(1, dashboard.ObrasVencidas);

        var portals = await repository.GetEstadisticasPortalesAsync(activeWork.Id, CancellationToken.None);
        Assert.NotNull(portals);
        Assert.Single(portals);
        Assert.Equal(3, portals[0].ViviendasTotales);
        Assert.Equal(1, portals[0].ViviendasPendientes);
        Assert.Equal(1, portals[0].ViviendasFavorables);
        Assert.Equal(1, portals[0].InspeccionesIncompletas);

        var analytics = await repository.GetAnaliticaAsync(new AnalyticsFilter(start, new DateOnly(2026, 1, 10),
            null, null, null, null), CancellationToken.None);
        Assert.Equal(4, analytics.TotalInspecciones);
        Assert.Equal(1, analytics.Favorables);
        Assert.Equal(2, analytics.Desfavorables);
        Assert.Equal(1, analytics.Incompletas);

        var comparison = await repository.CompararObrasAsync([activeWork.Id, overdueWork.Id], CancellationToken.None);
        Assert.Equal(2, comparison.Count);
        Assert.Equal(1, comparison.Single(item => item.ObraId == activeWork.Id).Favorables);
        Assert.Equal(1, comparison.Single(item => item.ObraId == overdueWork.Id).Desfavorables);
    }

    private static Vivienda CreateHome(Guid manoId, string door)
    {
        var vivienda = new Vivienda(manoId, door);
        vivienda.EstablecerHabitaciones(["General"]);
        return vivienda;
    }

    private static Inspeccion CreateInspection(Vivienda vivienda, VersionNormativa version,
        PuntoMedicion point, DateOnly date, decimal value)
    {
        var inspection = new Inspeccion(Guid.NewGuid(), vivienda.Id, "tecnico-1", date,
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        var room = vivienda.Habitaciones.Single();
        var measurement = new Medicion(inspection.Id, room.Id, point.Id, point.Codigo, point.Nombre,
            point.Tipo, version.Codigo, 10m, point.Unidad, obligatoria: true);
        measurement.ActualizarValor(value, "tecnico-1", null, DateTimeOffset.UtcNow);
        inspection.AgregarMedicion(measurement);
        inspection.RecalcularEstado(DateTimeOffset.UtcNow);
        return inspection;
    }
}