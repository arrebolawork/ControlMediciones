using System.Net;
using System.Net.Http.Json;
using ControlMediciones.Domain;
using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Reporting;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Repositories;
using ControlMediciones.Server.Integrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ControlMediciones.IntegrationTests;

public sealed class ErpAdapterTests
{
    [Fact]
    public async Task SendsInspectionToConfiguredHttpsAdapterWithIdempotencyKey()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new StubHttpMessageHandler(request =>
        {
            capturedRequest = request;
            return new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new { reference = "ERP-1001" })
            };
        });
        using var httpClient = new HttpClient(handler);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Integrations:Erp:Endpoint"] = "https://erp.example.test/api/inspections",
            ["Integrations:Erp:ApiKey"] = "test-token"
        }).Build();
        var adapter = new HttpErpAdapter(httpClient, configuration);
        var inspection = new InspeccionDto(Guid.NewGuid(), 2, Guid.NewGuid(), "tecnico-1",
            new DateOnly(2026, 8, 1), Guid.NewGuid(), "RITE-2026.1", EstadoInspeccion.Favorable,
            DateTimeOffset.UtcNow, []);

        var result = await adapter.SendInspectionAsync(inspection, "inspection-key-2", CancellationToken.None);

        Assert.Equal("ERP-1001", result.ReferenciaExterna);
        Assert.Equal(HttpMethod.Post, capturedRequest!.Method);
        Assert.Equal("https://erp.example.test/api/inspections", capturedRequest.RequestUri!.ToString());
        Assert.Equal("Bearer", capturedRequest.Headers.Authorization!.Scheme);
        Assert.Equal("test-token", capturedRequest.Headers.Authorization.Parameter);
        Assert.Equal("inspection-key-2", capturedRequest.Headers.GetValues("Idempotency-Key").Single());
    }

    [Fact]
    public async Task RejectsAnUnconfiguredOrNonHttpsAdapterEndpoint()
    {
        using var httpClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Integrations:Erp:Endpoint"] = "http://erp.example.test/api/inspections",
            ["Integrations:Erp:ApiKey"] = "test-token"
        }).Build();
        var adapter = new HttpErpAdapter(httpClient, configuration);
        var inspection = new InspeccionDto(Guid.NewGuid(), 0, Guid.NewGuid(), "tecnico-1",
            new DateOnly(2026, 8, 1), Guid.NewGuid(), "RITE-2026.1", EstadoInspeccion.Incompleta,
            DateTimeOffset.UtcNow, []);

        await Assert.ThrowsAsync<ControlMediciones.Application.Common.ExternalIntegrationException>(() =>
            adapter.SendInspectionAsync(inspection, "key", CancellationToken.None));
    }

    [Fact]
    public async Task SuccessfulErpSubmissionIsAudited()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ControlMedicionesDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var obra = new Obra("Obra ERP");
        var hierarchy = ResidentialTestHierarchy.Create(obra.Id, "Portal ERP", "Mano ERP", 1);
        var vivienda = new Vivienda(hierarchy.Mano.Id, "A");
        var version = new VersionNormativa("RITE-ERP", "Normativa ERP", new DateOnly(2026, 1, 1));
        var inspection = new Inspeccion(Guid.NewGuid(), vivienda.Id, "tecnico-1", new DateOnly(2026, 8, 1),
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        dbContext.AddRange(obra, hierarchy.Portal, hierarchy.Escalera, hierarchy.Planta, hierarchy.Mano,
            vivienda, version, inspection);
        await dbContext.SaveChangesAsync();

        var repository = new InspectionRepository(dbContext);
        var handler = new ExportarInspeccionErpCommandHandler(repository, new TestErpAdapter());
        var result = await handler.Handle(new ExportarInspeccionErpCommand(inspection.Id, "admin-1"),
            CancellationToken.None);
        var audit = await repository.GetAuditoriaAsync(inspection.Id, CancellationToken.None);

        Assert.Equal("ERP-REF-01", result!.ReferenciaExterna);
        Assert.Contains(audit!, entry => entry.Action == "EnviarERP" && entry.NewValue == "ERP-REF-01");
    }
}

internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
    : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken) => Task.FromResult(respond(request));
}

internal sealed class TestErpAdapter : IErpAdapter
{
    public Task<ErpSubmissionResult> SendInspectionAsync(InspeccionDto inspection, string idempotencyKey,
        CancellationToken cancellationToken) =>
        Task.FromResult(new ErpSubmissionResult("ERP-REF-01", DateTimeOffset.UtcNow));
}