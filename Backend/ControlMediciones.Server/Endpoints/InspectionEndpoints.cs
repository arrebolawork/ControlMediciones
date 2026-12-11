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

        return endpoints;
    }
}

public sealed record CreateInspeccionRequest(DateOnly Fecha);

public sealed record UpdateMedicionRequest(decimal? Valor, string? Observaciones);