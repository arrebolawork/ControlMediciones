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
    internal static readonly Guid TestViviendaId = Guid.Parse("a57e78c2-f759-4c44-95e1-9ae3d2c17a63");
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
    public async Task StructuredWorkEndpointsRequireTheManageWorksPermission()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Consulta");
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/obras/estructura")
        {
            Content = JsonContent.Create(new { })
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
    public async Task ChecklistEndpointReturnsAllTasksAsPendingForAnAuthenticatedSession()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Consulta");

        var response = await client.GetAsync($"/api/viviendas/{TestViviendaId}/puesta-marcha");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tasks = await response.Content.ReadFromJsonAsync<List<TareaPuestaMarchaDto>>(TestJsonOptions);
        Assert.NotNull(tasks);
        Assert.Equal(CatalogoPuestaMarcha.Tareas.Count, tasks.Count);
        Assert.All(tasks, task => Assert.False(task.Completada));
    }

    [Fact]
    public async Task TechnicianCanUpdateChecklistButReadOnlyRoleCannot()
    {
        using var factory = CreateFactory();
        using var technician = CreateClient(factory, "Técnico");
        var token = await GetCsrfToken(technician);
        using var technicianRequest = new HttpRequestMessage(HttpMethod.Put,
            $"/api/viviendas/{TestViviendaId}/puesta-marcha/{CatalogoPuestaMarcha.Tareas[0].Clave}")
        {
            Content = JsonContent.Create(new { completada = true })
        };
        technicianRequest.Headers.Add("X-CSRF-TOKEN", token);

        var technicianResponse = await technician.SendAsync(technicianRequest);

        Assert.Equal(HttpStatusCode.NoContent, technicianResponse.StatusCode);

        using var readOnly = CreateClient(factory, "Consulta");
        var readOnlyToken = await GetCsrfToken(readOnly);
        using var readOnlyRequest = new HttpRequestMessage(HttpMethod.Put,
            $"/api/viviendas/{TestViviendaId}/puesta-marcha/{CatalogoPuestaMarcha.Tareas[0].Clave}")
        {
            Content = JsonContent.Create(new { completada = false })
        };
        readOnlyRequest.Headers.Add("X-CSRF-TOKEN", readOnlyToken);

        var readOnlyResponse = await readOnly.SendAsync(readOnlyRequest);

        Assert.Equal(HttpStatusCode.Forbidden, readOnlyResponse.StatusCode);
    }

    [Fact]
    public async Task ChecklistEndpointRejectsUnknownTaskKeys()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Técnico");
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Put,
            $"/api/viviendas/{TestViviendaId}/puesta-marcha/tarea-desconocida")
        {
            Content = JsonContent.Create(new { completada = true })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnyAuthenticatedUserCanAddNotesAndReadTheWorkHistory()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Consulta");
        var worksResponse = await client.GetAsync("/api/obras?page=1&pageSize=10");
        var works = await worksResponse.Content.ReadFromJsonAsync<PagedResult<ObraDto>>(TestJsonOptions);
        Assert.NotNull(works);
        var obraId = Assert.Single(works.Items).Id;
        var token = await GetCsrfToken(client);

        using var firstRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/obras/{obraId}/notas")
        {
            Content = JsonContent.Create(new { contenido = "Primera nota", autor = "usuario manipulado" })
        };
        firstRequest.Headers.Add("X-CSRF-TOKEN", token);
        var firstResponse = await client.SendAsync(firstRequest);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var firstNote = await firstResponse.Content.ReadFromJsonAsync<NotaObraDto>(TestJsonOptions);
        Assert.NotNull(firstNote);
        Assert.Equal("test@example.com", firstNote.Autor);

        await Task.Delay(10);
        using var secondRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/obras/{obraId}/notas")
        {
            Content = JsonContent.Create(new { contenido = "Segunda nota" })
        };
        secondRequest.Headers.Add("X-CSRF-TOKEN", token);
        var secondResponse = await client.SendAsync(secondRequest);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);

        var historyResponse = await client.GetAsync($"/api/obras/{obraId}/notas");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        var notes = await historyResponse.Content.ReadFromJsonAsync<List<NotaObraDto>>(TestJsonOptions);

        Assert.NotNull(notes);
        Assert.Equal(2, notes.Count);
        Assert.Equal("Segunda nota", notes[0].Contenido);
        Assert.Equal(new[] { "Segunda nota", "Primera nota" }, notes.Select(note => note.Contenido));
        Assert.All(notes, note => Assert.Equal("test@example.com", note.Autor));
    }

    [Fact]
    public async Task CreatingWorkNotesRequiresAnAuthenticatedSession()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/obras/{Guid.NewGuid()}/notas")
        {
            Content = JsonContent.Create(new { contenido = "Nota sin sesión" })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreatingWorkNotesRejectsBlankContent()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Consulta");
        var token = await GetCsrfToken(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/obras/{Guid.NewGuid()}/notas")
        {
            Content = JsonContent.Create(new { contenido = "   " })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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
                "Host=localhost;Port=5432;Database=ControlMedicionesApiTests;Username=postgres");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Host=localhost;Port=5432;Database=ControlMedicionesApiTests;Username=postgres"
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
                services.RemoveAll<IPuestaMarchaRepository>();
                services.AddSingleton<IPuestaMarchaRepository, FakePuestaMarchaRepository>();
                services.RemoveAll<INotasObraRepository>();
                services.AddSingleton<INotasObraRepository, FakeNotasObraRepository>();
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

internal sealed class FakePuestaMarchaRepository : IPuestaMarchaRepository
{
    private readonly Dictionary<Guid, Dictionary<string, bool>> estados = new()
    {
        [WorksEndpointTests.TestViviendaId] = new(StringComparer.Ordinal)
    };

    public Task<IReadOnlyDictionary<string, bool>?> GetEstadosAsync(Guid viviendaId,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, bool>?>(estados.GetValueOrDefault(viviendaId));

    public Task<bool> ActualizarEstadoAsync(Guid viviendaId, string clave, bool completada,
        CancellationToken cancellationToken)
    {
        if (!estados.TryGetValue(viviendaId, out var tareas))
        {
            return Task.FromResult(false);
        }

        tareas[clave] = completada;
        return Task.FromResult(true);
    }
}

internal sealed class FakeNotasObraRepository : INotasObraRepository
{
    private readonly Dictionary<Guid, List<NotaObraDto>> notas = [];

    public Task<IReadOnlyList<NotaObraDto>?> GetByObraAsync(Guid obraId,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<NotaObraDto> result = notas.GetValueOrDefault(obraId, [])
            .OrderByDescending(nota => nota.FechaUtc)
            .ThenByDescending(nota => nota.Id)
            .ToArray();
        return Task.FromResult<IReadOnlyList<NotaObraDto>?>(result);
    }

    public Task<NotaObraDto?> CreateAsync(Guid obraId, string autorId, string autor, string contenido,
        CancellationToken cancellationToken)
    {
        var nota = new NotaObraDto(Guid.NewGuid(), obraId, autor, contenido.Trim(), DateTimeOffset.UtcNow);
        if (!notas.TryGetValue(obraId, out var obraNotas))
        {
            obraNotas = [];
            notas.Add(obraId, obraNotas);
        }

        obraNotas.Add(nota);
        return Task.FromResult<NotaObraDto?>(nota);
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
        obra.Portales.SelectMany(portal => portal.Escaleras).SelectMany(escalera => escalera.Plantas)
            .SelectMany(planta => planta.Manos).SelectMany(mano => mano.Viviendas).Count());
}