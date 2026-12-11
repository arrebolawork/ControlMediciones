using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace ControlMediciones.Server.Security;

public sealed class AntiforgeryGuardMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        var isApiMutation = context.Request.Path.StartsWithSegments("/api")
            && !HttpMethods.IsGet(context.Request.Method)
            && !HttpMethods.IsHead(context.Request.Method)
            && !HttpMethods.IsOptions(context.Request.Method);

        var isValid = false;
        if (isApiMutation)
        {
            try
            {
                isValid = await antiforgery.IsRequestValidAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
            }
        }

        if (isApiMutation && !isValid)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Type = "about:blank",
                Title = "Token antifalsificación no válido.",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Solicite un token CSRF y vuelva a intentarlo."
            }, cancellationToken: context.RequestAborted);
            return;
        }

        await next(context);
    }
}