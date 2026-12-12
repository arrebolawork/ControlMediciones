using System.Security.Claims;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ControlMediciones.Server.Endpoints;

public static class WorksEndpoints
{
    public static IEndpointRouteBuilder MapWorksEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var obras = endpoints.MapGroup("/api/obras");
        obras.MapPost("/estructura/previsualizar", async (CrearObraConEstructuraInput input, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var preview = await sender.Send(new PrevisualizarObraConEstructuraQuery(input), cancellationToken);
            return Results.Ok(preview);
        }).RequireAuthorization("ManageWorks");
        obras.MapPost("/estructura", async (CrearObraConEstructuraInput input, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var obra = await sender.Send(new CrearObraConEstructuraCommand(input), cancellationToken);
            return Results.Created($"/api/obras/{obra.Id}", obra);
        }).RequireAuthorization("ManageWorks");
        obras.MapGet("", async (string? search, string? cliente, EstadoObra? estado,
            ISender sender, CancellationToken cancellationToken, int page = 1, int pageSize = 20) =>
            Results.Ok(await sender.Send(new GetObrasQuery(search, cliente, estado, page, pageSize), cancellationToken)));
        obras.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var obra = await sender.Send(new GetObraQuery(id), cancellationToken);
            return obra is null ? Results.NotFound() : Results.Ok(obra);
        });
        obras.MapGet("/{obraId:guid}/notas", async (Guid obraId, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var notas = await sender.Send(new GetNotasObraQuery(obraId), cancellationToken);
            return notas is null ? Results.NotFound() : Results.Ok(notas);
        }).RequireAuthorization();
        obras.MapPost("/{obraId:guid}/notas", async (Guid obraId, CrearNotaObraRequest request,
            HttpContext context, ISender sender, CancellationToken cancellationToken) =>
        {
            var autorId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(autorId))
            {
                return Results.Unauthorized();
            }

            var autor = context.User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrWhiteSpace(autor))
            {
                autor = context.User.Identity?.Name;
            }

            if (string.IsNullOrWhiteSpace(autor))
            {
                autor = autorId;
            }
            var nota = await sender.Send(new CrearNotaObraCommand(obraId, autorId, autor, request.Contenido),
                cancellationToken);
            return nota is null
                ? Results.NotFound()
                : Results.Created($"/api/obras/{obraId}/notas", nota);
        }).RequireAuthorization();
        obras.MapPost("", async (CreateObraCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var obra = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/obras/{obra.Id}", obra);
        }).RequireAuthorization("ManageWorks");
        obras.MapPut("/{id:guid}", async (Guid id, UpdateObraRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var obra = await sender.Send(new UpdateObraCommand(id, request.Nombre, request.Cliente,
                request.Direccion, request.FechaInicio, request.FechaLimiteEntrega, request.Estado,
                request.Observaciones), cancellationToken);
            return obra is null ? Results.NotFound() : Results.Ok(obra);
        }).RequireAuthorization("ManageWorks");
        obras.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(new DeleteObraCommand(id), cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization("ManageWorks");

        obras.MapGet("/{obraId:guid}/portales", async (Guid obraId, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var portales = await sender.Send(new GetPortalesQuery(obraId), cancellationToken);
            return portales is null ? Results.NotFound() : Results.Ok(portales);
        });
        obras.MapPost("/{obraId:guid}/portales", async (Guid obraId, PortalRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var portal = await sender.Send(new CreatePortalCommand(obraId, request.Nombre, request.Observaciones),
                cancellationToken);
            return portal is null ? Results.NotFound() : Results.Created($"/api/portales/{portal.Id}", portal);
        }).RequireAuthorization("ManageWorks");
        obras.MapGet("/{obraId:guid}/viviendas", async (Guid obraId, string? search, EstadoVivienda? estado,
            ISender sender, CancellationToken cancellationToken, int page = 1, int pageSize = 20) =>
        {
            var viviendas = await sender.Send(new GetViviendasByObraQuery(obraId, search, estado, page, pageSize),
                cancellationToken);
            return viviendas is null ? Results.NotFound() : Results.Ok(viviendas);
        });

        var portales = endpoints.MapGroup("/api/portales");
        portales.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var portal = await sender.Send(new GetPortalQuery(id), cancellationToken);
            return portal is null ? Results.NotFound() : Results.Ok(portal);
        });
        portales.MapPut("/{id:guid}", async (Guid id, PortalRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var portal = await sender.Send(new UpdatePortalCommand(id, request.Nombre, request.Observaciones),
                cancellationToken);
            return portal is null ? Results.NotFound() : Results.Ok(portal);
        }).RequireAuthorization("ManageWorks");
        portales.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(new DeletePortalCommand(id), cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization("ManageWorks");
        portales.MapGet("/{portalId:guid}/manos", async (Guid portalId, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var manos = await sender.Send(new GetManosQuery(portalId), cancellationToken);
            return manos is null ? Results.NotFound() : Results.Ok(manos);
        });
        portales.MapPost("/{portalId:guid}/manos", async (Guid portalId, ManoRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var mano = await sender.Send(new CreateManoCommand(portalId, request.Nombre,
                request.NumeroHabitacionesPredeterminado), cancellationToken);
            return mano is null ? Results.NotFound() : Results.Created($"/api/manos/{mano.Id}", mano);
        }).RequireAuthorization("ManageWorks");
        portales.MapGet("/{portalId:guid}/viviendas", async (Guid portalId, string? search, EstadoVivienda? estado,
            ISender sender, CancellationToken cancellationToken, int page = 1, int pageSize = 20) =>
        {
            var viviendas = await sender.Send(new GetViviendasByPortalQuery(portalId, search, estado, page, pageSize),
                cancellationToken);
            return viviendas is null ? Results.NotFound() : Results.Ok(viviendas);
        });

        var manos = endpoints.MapGroup("/api/manos");
        manos.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var mano = await sender.Send(new GetManoQuery(id), cancellationToken);
            return mano is null ? Results.NotFound() : Results.Ok(mano);
        });
        manos.MapPut("/{id:guid}", async (Guid id, ManoRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var mano = await sender.Send(new UpdateManoCommand(id, request.Nombre,
                request.NumeroHabitacionesPredeterminado), cancellationToken);
            return mano is null ? Results.NotFound() : Results.Ok(mano);
        }).RequireAuthorization("ManageWorks");
        manos.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(new DeleteManoCommand(id), cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization("ManageWorks");
        manos.MapGet("/{manoId:guid}/viviendas", async (Guid manoId, string? search, EstadoVivienda? estado,
            ISender sender, CancellationToken cancellationToken, int page = 1, int pageSize = 20) =>
        {
            var viviendas = await sender.Send(new GetViviendasByManoQuery(manoId, search, estado, page, pageSize),
                cancellationToken);
            return viviendas is null ? Results.NotFound() : Results.Ok(viviendas);
        });
        manos.MapPost("/{manoId:guid}/viviendas", async (Guid manoId, CreateViviendaRequest request,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var vivienda = await sender.Send(new CreateViviendaCommand(manoId, request.Planta,
                request.Puerta, request.Observaciones), cancellationToken);
            return vivienda is null ? Results.NotFound() : Results.Created($"/api/viviendas/{vivienda.Id}", vivienda);
        }).RequireAuthorization("ManageWorks");

        var viviendas = endpoints.MapGroup("/api/viviendas");
        viviendas.MapGet("/{id:guid}/puesta-marcha", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var tareas = await sender.Send(new GetChecklistPuestaMarchaQuery(id), cancellationToken);
            return tareas is null ? Results.NotFound() : Results.Ok(tareas);
        });
        viviendas.MapPut("/{id:guid}/puesta-marcha/{clave}", async (Guid id, string clave,
            ActualizarTareaPuestaMarchaRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var actualizado = await sender.Send(
                new ActualizarTareaPuestaMarchaCommand(id, clave, request.Completada), cancellationToken);
            return actualizado ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization("ManageInspections");
        viviendas.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var vivienda = await sender.Send(new GetViviendaQuery(id), cancellationToken);
            return vivienda is null ? Results.NotFound() : Results.Ok(vivienda);
        });
        viviendas.MapPut("/{id:guid}", async (Guid id, UpdateViviendaRequest request, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var vivienda = await sender.Send(new UpdateViviendaCommand(id, request.Planta, request.Puerta,
                request.Estado, request.Observaciones), cancellationToken);
            return vivienda is null ? Results.NotFound() : Results.Ok(vivienda);
        }).RequireAuthorization("ManageWorks");
        viviendas.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(new DeleteViviendaCommand(id), cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization("ManageWorks");
        viviendas.MapGet("/{id:guid}/habitaciones", async (Guid id, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var habitaciones = await sender.Send(new GetHabitacionesQuery(id), cancellationToken);
            return habitaciones is null ? Results.NotFound() : Results.Ok(habitaciones);
        });
        viviendas.MapPut("/{id:guid}/habitaciones", async (Guid id, UpdateHabitacionesRequest request,
            ISender sender, CancellationToken cancellationToken) =>
        {
            var habitaciones = await sender.Send(new UpdateHabitacionesCommand(id, request.Habitaciones), cancellationToken);
            return habitaciones is null ? Results.NotFound() : Results.Ok(habitaciones);
        }).RequireAuthorization("ManageWorks");

        return endpoints;
    }
}

public sealed record UpdateObraRequest(
    string Nombre,
    string? Cliente,
    string? Direccion,
    DateOnly? FechaInicio,
    DateOnly? FechaLimiteEntrega,
    EstadoObra Estado,
    string? Observaciones);

public sealed record PortalRequest(string Nombre, string? Observaciones);

public sealed record ManoRequest(string Nombre, int NumeroHabitacionesPredeterminado);

public sealed record CreateViviendaRequest(int Planta, string Puerta, string? Observaciones);

public sealed record UpdateViviendaRequest(int Planta, string Puerta, EstadoVivienda Estado, string? Observaciones);

public sealed record UpdateHabitacionesRequest(IReadOnlyList<ConfiguracionHabitacion> Habitaciones);

public sealed record ActualizarTareaPuestaMarchaRequest(bool Completada);

public sealed record CrearNotaObraRequest(string Contenido);