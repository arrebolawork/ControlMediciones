using System.Security.Claims;
using ControlMediciones.Application.Notifications;
using MediatR;

namespace ControlMediciones.Server.Endpoints;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/notificaciones", async (HttpContext context, ISender sender,
            CancellationToken cancellationToken, bool soloNoLeidas = false) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await sender.Send(new GetNotificationsQuery(userId, soloNoLeidas), cancellationToken));
        });

        endpoints.MapGet("/api/notificaciones/no-leidas/count", async (HttpContext context,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var count = await sender.Send(new GetUnreadNotificationCountQuery(userId), cancellationToken);
            return Results.Ok(new { count });
        });

        endpoints.MapPut("/api/notificaciones/{id:guid}/leida", async (Guid id, HttpContext context,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var marked = await sender.Send(new MarkNotificationReadCommand(id, userId), cancellationToken);
            return marked ? Results.NoContent() : Results.NotFound();
        });

        return endpoints;
    }
}