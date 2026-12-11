using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ControlMediciones.Application.Common;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using ControlMediciones.Server;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ControlMediciones.IntegrationTests;

public sealed class WorksEndpointTests
{
    private static readonly JsonSerializerOptions TestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    [Fact]
    public async Task ReadEndpointReturnsPagedWorksForAnAuthenticatedSession()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Supervisor");

        var response = await client.GetAsync("/api/obras?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<ObraDto>>(TestJsonOptions);
        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.Equal("Obra de prueba", result.Items[0].Nombre);
    }

    [Fact]
    public async Task WriteEndpointRequiresAManagementRoleAfterCsrfValidation()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Consulta");
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/obras")
        {
            Content = JsonContent.Create(new
            {
                nombre = "Obra no permitida",
                cliente = (string?)null,
                direccion = (string?)null,
                fechaInicio = (DateOnly?)null,
                fechaLimiteEntrega = (DateOnly?)null,
                observaciones = (string?)null
            })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateEndpointRunsValidationAndReturnsCreatedResponse()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Administrador");
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/obras")
        {
            Content = JsonContent.Create(new
            {
                nombre = "  Obra creada  ",
                cliente = "Cliente",
                direccion = "Calle 1",
                fechaInicio = (DateOnly?)null,
                fechaLimiteEntrega = (DateOnly?)null,
                observaciones = (string?)null
            })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ObraDto>(TestJsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Obra creada", created.Nombre);
    }

    [Fact]
    public async Task CreateEndpointReturnsValidationProblemForInvalidInput()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Administrador");
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/obras")
        {
            Content = JsonContent.Create(new
            {
                nombre = " ",
                cliente = (string?)null,
                direccion = (string?)null,
                fechaInicio = (DateOnly?)null,
                fechaLimiteEntrega = (DateOnly?)null,
                observaciones = (string?)null
            })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ConsultationRoleCannotChangeNormativeRulesOrCreateInspections()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Consulta");
        var token = await GetCsrfToken(client);

        using var normativeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/normativa/versiones")
        {
            Content = JsonContent.Create(new { })
        };
        normativeRequest.Headers.Add("X-CSRF-TOKEN", token);
        var normativeResponse = await client.SendAsync(normativeRequest);

        using var inspectionRequest = new HttpRequestMessage(HttpMethod.Post,
            $"/api/viviendas/{Guid.NewGuid()}/inspecciones")
        {
            Content = JsonContent.Create(new { fecha = "2026-06-01" })
        };
        inspectionRequest.Headers.Add("X-CSRF-TOKEN", token);
        var inspectionResponse = await client.SendAsync(inspectionRequest);

        Assert.Equal(HttpStatusCode.Forbidden, normativeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, inspectionResponse.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Server=(localdb)\\MSSQLLocalDB;Database=ControlMedicionesApiTests;Trusted_Connection=True;TrustServerCertificate=True");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Server=(localdb)\\MSSQLLocalDB;Database=ControlMedicionesApiTests;Trusted_Connection=True;TrustServerCertificate=True"
                }));
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = HeaderAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = HeaderAuthHandler.SchemeName;
                    options.DefaultScheme = HeaderAuthHandler.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, HeaderAuthHandler>(HeaderAuthHandler.SchemeName, _ => { });
                services.RemoveAll<IObrasRepository>();
                services.AddScoped<IObrasRepository, FakeObrasRepository>();
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string role)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    private static async Task<string> GetCsrfToken(HttpClient client)
    {
        var response = await client.GetAsync("/api/auth/csrf");
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("token").GetString()!;
    }
}

internal sealed class HeaderAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "HeaderTest";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = Request.Headers["X-Test-Role"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "test-user"),
            new Claim(ClaimTypes.Name, "test@example.com"),
            new Claim(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

internal sealed class FakeObrasRepository : IObrasRepository
{
    private readonly Dictionary<Guid, Obra> obras = [];

    public FakeObrasRepository()
    {
        var obra = new Obra("Obra de prueba");
        obras.Add(obra.Id, obra);
    }

    public Task<PagedResult<ObraDto>> GetPageAsync(ObraFilters filters, CancellationToken cancellationToken)
    {
        var items = obras.Values
            .Where(obra => string.IsNullOrWhiteSpace(filters.Search)
                || obra.Nombre.Contains(filters.Search, StringComparison.OrdinalIgnoreCase))
            .Select(ToDto)
            .ToArray();
        var pageItems = items.Skip((filters.Page - 1) * filters.PageSize).Take(filters.PageSize).ToArray();
        return Task.FromResult(new PagedResult<ObraDto>(pageItems, filters.Page, filters.PageSize, items.Length));
    }

    public Task<ObraDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(obras.TryGetValue(id, out var obra) ? ToDto(obra) : null);

    public Task<Obra?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(obras.GetValueOrDefault(id));

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(obras.ContainsKey(id));

    public Task AddAsync(Obra obra, CancellationToken cancellationToken)
    {
        obras.Add(obra.Id, obra);
        return Task.CompletedTask;
    }

    public void Remove(Obra obra) => obras.Remove(obra.Id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static ObraDto ToDto(Obra obra) => new(
        obra.Id, obra.Nombre, obra.Cliente, obra.Direccion, obra.FechaInicio, obra.FechaLimiteEntrega,
        obra.Estado, obra.Observaciones, obra.Portales.Count,
        obra.Portales.SelectMany(portal => portal.Manos).SelectMany(mano => mano.Viviendas).Count());
}