using ControlMediciones.Application.Reporting;
using MediatR;

namespace ControlMediciones.Server.Endpoints;

public static class ReportingEndpoints
{
    public static IEndpointRouteBuilder MapReportingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/dashboard", async (DateOnly? fecha, int diasProximos, ISender sender,
            CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetDashboardQuery(fecha, diasProximos), cancellationToken)));

        endpoints.MapGet("/api/obras/{obraId:guid}/estadisticas-portales", async (Guid obraId, ISender sender,
            CancellationToken cancellationToken) =>
        {
            var statistics = await sender.Send(new GetEstadisticasPortalesQuery(obraId), cancellationToken);
            return statistics is null ? Results.NotFound() : Results.Ok(statistics);
        });

        endpoints.MapGet("/api/analitica", async (DateOnly? desde, DateOnly? hasta, Guid? obraId,
            Guid? portalId, string? tecnicoId, string? versionNormativa, ISender sender,
            CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetAnaliticaQuery(desde, hasta, obraId, portalId,
                tecnicoId, versionNormativa), cancellationToken)));

        endpoints.MapPost("/api/analitica/obras/comparar", async (CompareWorksRequest request, ISender sender,
            CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new CompararObrasQuery(request.ObraIds), cancellationToken)));

        return endpoints;
    }
}

public sealed record CompareWorksRequest(IReadOnlyCollection<Guid> ObraIds);