using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using ControlMediciones.Application;
using ControlMediciones.Application.Common;
using ControlMediciones.Application.Security;
using ControlMediciones.Application.Reporting;
using ControlMediciones.Application.Users;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Identity;
using ControlMediciones.Server.Security;
using ControlMediciones.Server.Endpoints;
using ControlMediciones.Server.Integrations;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddApplication();
builder.Services.AddHttpClient<IErpAdapter, HttpErpAdapter>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
builder.Services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddCors(options =>
{
    var frontendOrigin = builder.Configuration["Frontend:Origin"];

    if (string.IsNullOrWhiteSpace(frontendOrigin))
    {
        if (builder.Environment.IsProduction())
        {
            throw new InvalidOperationException(
                "Configure Frontend:Origin con el dominio HTTPS del frontend.");
        }

        frontendOrigin = "http://localhost:5173";
    }

    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(frontendOrigin.TrimEnd('/'))
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Render termina HTTPS en su proxy y reenvía X-Forwarded-* al contenedor.
// Se confía en el proxy de la plataforma; el contenedor no debe exponerse
// directamente fuera de Render.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-ControlMediciones.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "__Host-ControlMediciones.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Path = "/";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ManageWorks", policy =>
        policy.RequireRole(RoleNames.Administrator, RoleNames.Supervisor));
    options.AddPolicy("ManageNormativa", policy =>
        policy.RequireRole(RoleNames.Administrator, RoleNames.Supervisor));
    options.AddPolicy("ManageInspections", policy =>
        policy.RequireRole(RoleNames.Administrator, RoleNames.Supervisor, RoleNames.Technician));
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Type = "about:blank",
            Title = "Demasiados intentos de acceso.",
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Espere antes de volver a intentarlo."
        }, cancellationToken: cancellationToken);
    };
});

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsEnvironment("Testing"))
{
    await IdentityInitializer.InitializeAsync(app.Services, app.Configuration,
        app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityInitializer"),
        builder.Configuration.GetValue<bool>("Database:ApplyMigrations"));
}

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
    logger.LogError(exception, "Error no controlado atendiendo {Method} {Path}",
        context.Request.Method, context.Request.Path);

    if (exception is ValidationException validationException)
    {
        var errors = validationException.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray());
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await Results.ValidationProblem(errors).ExecuteAsync(context);
        return;
    }

    if (exception is ConcurrencyConflictException)
    {
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await Results.Problem(
            type: "about:blank",
            title: "La inspección ha cambiado.",
            statusCode: StatusCodes.Status409Conflict,
            detail: "Recarga los datos y vuelve a resolver el conflicto.").ExecuteAsync(context);
        return;
    }

    if (exception is ExternalIntegrationException integrationException)
    {
        context.Response.StatusCode = integrationException.StatusCode;
        await Results.Problem(
            type: "about:blank",
            title: "La integración empresarial no está disponible.",
            statusCode: integrationException.StatusCode,
            detail: integrationException.Message).ExecuteAsync(context);
        return;
    }

    if (exception is DbUpdateException)
    {
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await Results.Problem(
            type: "about:blank",
            title: "La operación entra en conflicto con datos existentes.",
            statusCode: StatusCodes.Status409Conflict,
            detail: "Comprueba las referencias y que no exista ya un registro con los mismos datos.").ExecuteAsync(context);
        return;
    }

    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await Results.Problem(
        type: "about:blank",
        title: "Se produjo un error interno.",
        statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(context);
}));

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<AntiforgeryGuardMiddleware>();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapWorksEndpoints();
app.MapNormativaEndpoints();
app.MapInspectionEndpoints();
app.MapReportingEndpoints();
app.MapNotificationEndpoints();
app.MapErpEndpoints();
app.MapGet("/health/live", () => Results.Ok(new { status = "healthy" })).AllowAnonymous();
app.MapGet("/health/ready", async (ControlMedicionesDbContext dbContext, ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    try
    {
        if (await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            return Results.Ok(new { status = "ready" });
        }
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "La comprobación de disponibilidad no pudo conectar con PostgreSQL.");
    }

    return Results.Problem(
        type: "about:blank",
        title: "La base de datos no está disponible.",
        statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var tokens = antiforgery.GetAndStoreTokens(context);
    return Results.Ok(new { token = tokens.RequestToken });
}).AllowAnonymous();

app.MapPost("/api/auth/login", async (LoginRequest request, IValidator<LoginRequest> validator,
    SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager,
    ILogger<Program> logger, HttpContext context, CancellationToken cancellationToken) =>
{
    var validation = await validator.ValidateAsync(request, cancellationToken);
    if (!validation.IsValid)
    {
        return Results.ValidationProblem(validation.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()));
    }

    var signIn = await signInManager.PasswordSignInAsync(request.Email, request.Password,
        request.RememberMe, lockoutOnFailure: true);
    if (!signIn.Succeeded)
    {
        logger.LogWarning("Intento de autenticación rechazado desde {RemoteAddress}",
            context.Connection.RemoteIpAddress?.ToString());
        return Results.Unauthorized();
    }

    var user = await userManager.FindByEmailAsync(request.Email);
    if (user is null)
    {
        await signInManager.SignOutAsync();
        return Results.Unauthorized();
    }

    var roles = await userManager.GetRolesAsync(user);
    logger.LogInformation("Autenticación correcta para el usuario {UserId}", user.Id);
    return Results.Ok(new AuthSession(user.Id, user.Email ?? string.Empty, user.DisplayName, roles));
}).AllowAnonymous().RequireRateLimiting("login");

app.MapPost("/api/auth/logout", async (SignInManager<ApplicationUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.NoContent();
});

app.MapGet("/api/auth/me", async (HttpContext context, UserManager<ApplicationUser> userManager) =>
{
    var user = await userManager.GetUserAsync(context.User);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var roles = await userManager.GetRolesAsync(user);
    return Results.Ok(new AuthSession(user.Id, user.Email ?? string.Empty, user.DisplayName, roles));
});

app.MapPost("/api/auth/change-password", async (ChangePasswordRequest request,
    IValidator<ChangePasswordRequest> validator, HttpContext context,
    UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
    CancellationToken cancellationToken) =>
{
    var validation = await validator.ValidateAsync(request, cancellationToken);
    if (!validation.IsValid)
    {
        return Results.ValidationProblem(validation.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()));
    }

    var user = await userManager.GetUserAsync(context.User);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
    if (!result.Succeeded)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["password"] = result.Errors.Select(error => error.Description).ToArray()
        });
    }

    await signInManager.RefreshSignInAsync(user);
    return Results.NoContent();
}).RequireRateLimiting("login");

var userEndpoints = app.MapGroup("/api/users")
    .RequireAuthorization(policy => policy.RequireRole(RoleNames.Administrator));
userEndpoints.MapGet("", async (ISender sender, CancellationToken cancellationToken) =>
    Results.Ok(await sender.Send(new ListUsersQuery(), cancellationToken)));
userEndpoints.MapPost("", async (CreateUserCommand command, ISender sender, CancellationToken cancellationToken) =>
{
    var result = await sender.Send(command, cancellationToken);
    return result.Succeeded
        ? Results.Created($"/api/users/{result.User!.Id}", result.User)
        : Results.ValidationProblem(new Dictionary<string, string[]> { ["user"] = result.Errors.ToArray() });
});

app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

public sealed record LoginRequest(string Email, string Password, bool RememberMe);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(request => request.NewPassword).NotEmpty().MinimumLength(12).MaximumLength(128);
    }
}

public sealed record AuthSession(string Id, string Email, string DisplayName, IEnumerable<string> Roles);

public partial class Program
{
}
