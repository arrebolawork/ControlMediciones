using System.Security.Claims;
using ControlMediciones.Application.Reporting;
using MediatR;

namespace ControlMediciones.Server.Endpoints;

public static class ErpEndpoints
{
    public static IEndpointRouteBuilder MapErpEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/integraciones/erp/inspecciones/{id:guid}", async (Guid id,
            HttpContext context, ISender sender, CancellationToken cancellationToken) =>
        {
            var actorId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new ExportarInspeccionErpCommand(id, actorId), cancellationToken);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).RequireAuthorization("ManageWorks");

        return endpoints;
    }
}