using ControlMediciones.Application.Inspections;
using MediatR;

namespace ControlMediciones.Server.Endpoints;

public static class NormativaEndpoints
{
    public static IEndpointRouteBuilder MapNormativaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var normativa = endpoints.MapGroup("/api/normativa");

        normativa.MapGet("/tipos-habitacion", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetTiposHabitacionQuery(), cancellationToken)));
        normativa.MapPost("/tipos-habitacion", async (CreateTipoHabitacionCommand command, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var tipo = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/normativa/tipos-habitacion/{tipo.Id}", tipo);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapPut("/tipos-habitacion/{id:guid}", async (Guid id, UpdateTipoHabitacionRequest request,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var tipo = await sender.Send(new UpdateTipoHabitacionCommand(id, request.Codigo, request.Nombre,
                request.Activo), cancellationToken);
            return tipo is null ? Results.NotFound() : Results.Ok(tipo);
        }).RequireAuthorization("ManageNormativa");

        normativa.MapGet("/puntos-medicion", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetPuntosMedicionQuery(), cancellationToken)));
        normativa.MapPost("/puntos-medicion", async (CreatePuntoMedicionCommand command, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var punto = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/normativa/puntos-medicion/{punto.Id}", punto);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapPut("/puntos-medicion/{id:guid}", async (Guid id, UpdatePuntoMedicionRequest request,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var punto = await sender.Send(new UpdatePuntoMedicionCommand(id, request.Codigo, request.Nombre,
                request.Tipo, request.Unidad, request.TipoHabitacionId, request.Activo), cancellationToken);
            return punto is null ? Results.NotFound() : Results.Ok(punto);
        }).RequireAuthorization("ManageNormativa");

        normativa.MapGet("/versiones", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetVersionesNormativaQuery(), cancellationToken)));
        normativa.MapPost("/versiones", async (CreateVersionNormativaCommand command, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var version = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/normativa/versiones/{version.Id}", version);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapPut("/versiones/{id:guid}", async (Guid id, UpdateVersionNormativaRequest request,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var version = await sender.Send(new UpdateVersionNormativaCommand(id, request.Codigo, request.Nombre,
                request.VigenteDesde, request.VigenteHasta), cancellationToken);
            return version is null ? Results.NotFound() : Results.Ok(version);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapGet("/versiones/{id:guid}/reglas", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var reglas = await sender.Send(new GetReglasVersionQuery(id), cancellationToken);
            return reglas is null ? Results.NotFound() : Results.Ok(reglas);
        });
        normativa.MapPost("/versiones/{id:guid}/reglas", async (Guid id, AddReglaRequest request,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var regla = await sender.Send(new AddReglaNormativaCommand(id, request.PuntoMedicionId,
                request.Minimo, request.Unidad, request.Obligatoria), cancellationToken);
            return regla is null ? Results.NotFound() : Results.Created($"/api/normativa/reglas/{regla.Id}", regla);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapPut("/reglas/{id:guid}", async (Guid id, UpdateReglaRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var regla = await sender.Send(new UpdateReglaNormativaCommand(id, request.Minimo,
                request.Unidad, request.Obligatoria), cancellationToken);
            return regla is null ? Results.NotFound() : Results.Ok(regla);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapPost("/versiones/{id:guid}/activar", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var version = await sender.Send(new ActivarVersionNormativaCommand(id), cancellationToken);
            return version is null ? Results.NotFound() : Results.Ok(version);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapPost("/versiones/{id:guid}/archivar", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var version = await sender.Send(new ArchivarVersionNormativaCommand(id), cancellationToken);
            return version is null ? Results.NotFound() : Results.Ok(version);
        }).RequireAuthorization("ManageNormativa");
        normativa.MapGet("/vigente", async (DateOnly fecha, ISender sender, CancellationToken cancellationToken) =>
        {
            var version = await sender.Send(new GetNormativaVigenteQuery(fecha), cancellationToken);
            return version is null ? Results.NotFound() : Results.Ok(version);
        });

        return endpoints;
    }
}

public sealed record UpdateTipoHabitacionRequest(string Codigo, string Nombre, bool Activo);

public sealed record UpdatePuntoMedicionRequest(
    string Codigo,
    string Nombre,
    ControlMediciones.Domain.TipoPuntoMedicion Tipo,
    string Unidad,
    Guid? TipoHabitacionId,
    bool Activo);

public sealed record UpdateVersionNormativaRequest(
    string Codigo,
    string Nombre,
    DateOnly VigenteDesde,
    DateOnly? VigenteHasta);

public sealed record AddReglaRequest(Guid PuntoMedicionId, decimal Minimo, string Unidad, bool Obligatoria);

public sealed record UpdateReglaRequest(decimal Minimo, string Unidad, bool Obligatoria);