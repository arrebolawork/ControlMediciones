using System.Security.Claims;
using ControlMediciones.Application.Inspections;
using MediatR;

namespace ControlMediciones.Server.Endpoints;

public static class InspectionEndpoints
{
    public static IEndpointRouteBuilder MapInspectionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/viviendas/{viviendaId:guid}/inspecciones", async (Guid viviendaId,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var inspections = await sender.Send(new GetInspeccionesByViviendaQuery(viviendaId), cancellationToken);
            return inspections is null ? Results.NotFound() : Results.Ok(inspections);
        });

        endpoints.MapGet("/api/tecnicos/me/inspecciones", async (HttpContext context, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await sender.Send(new GetInspeccionesByTecnicoQuery(userId), cancellationToken));
        });

        endpoints.MapPost("/api/viviendas/{viviendaId:guid}/inspecciones", async (Guid viviendaId,
            CreateInspeccionRequest request, HttpContext context, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var actorId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return Results.Unauthorized();
            }

            var inspection = await sender.Send(new CreateInspeccionCommand(viviendaId, request.Fecha, actorId),
                cancellationToken);
            return inspection is null
                ? Results.NotFound()
                : Results.Created($"/api/inspecciones/{inspection.Id}", inspection);
        }).RequireAuthorization("ManageInspections");

        endpoints.MapGet("/api/inspecciones/{id:guid}", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var inspection = await sender.Send(new GetInspeccionQuery(id), cancellationToken);
            return inspection is null ? Results.NotFound() : Results.Ok(inspection);
        });

        endpoints.MapGet("/api/inspecciones/{id:guid}/auditoria", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var history = await sender.Send(new GetInspeccionAuditoriaQuery(id), cancellationToken);
            return history is null ? Results.NotFound() : Results.Ok(history);
        });

        endpoints.MapPut("/api/mediciones/{id:guid}", async (Guid id, UpdateMedicionRequest request,
            HttpContext context, ISender sender, CancellationToken cancellationToken) =>
        {
            var actorId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return Results.Unauthorized();
            }

            var inspection = await sender.Send(new UpdateMedicionCommand(id, request.Valor,
                request.Observaciones, actorId), cancellationToken);
            return inspection is null ? Results.NotFound() : Results.Ok(inspection);
        }).RequireAuthorization("ManageInspections");

        endpoints.MapPost("/api/sync/mediciones", async (SyncMeasurementRequest request,
            HttpContext context, ISender sender, CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new SincronizarMedicionCommand(request.OperationId,
                request.InspectionId, request.MeasurementId, request.ExpectedRevision, request.Valor,
                request.Observaciones, userId), cancellationToken);
            return result.Resultado switch
            {
                ResultadoSincronizacion.Aplicada => Results.Ok(result),
                ResultadoSincronizacion.Repetida => Results.Ok(result),
                ResultadoSincronizacion.Conflicto => Results.Conflict(result),
                ResultadoSincronizacion.NoEncontrada => Results.NotFound(result),
                _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
            };
        }).RequireAuthorization("ManageInspections");

        return endpoints;
    }
}

public sealed record CreateInspeccionRequest(DateOnly Fecha);

public sealed record UpdateMedicionRequest(decimal? Valor, string? Observaciones);

public sealed record SyncMeasurementRequest(
    Guid OperationId,
    Guid InspectionId,
    Guid MeasurementId,
    int ExpectedRevision,
    decimal? Valor,
    string? Observaciones);