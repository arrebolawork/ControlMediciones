using System.Net.Http.Headers;
using System.Net.Http.Json;
using ControlMediciones.Application.Common;
using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Reporting;

namespace ControlMediciones.Server.Integrations;

public sealed class HttpErpAdapter(HttpClient httpClient, IConfiguration configuration) : IErpAdapter
{
    public async Task<ErpSubmissionResult> SendInspectionAsync(InspeccionDto inspection, string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var endpoint = configuration["Integrations:Erp:Endpoint"];
        var apiKey = configuration["Integrations:Erp:ApiKey"];
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) || endpointUri.Scheme != Uri.UriSchemeHttps
            || string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ExternalIntegrationException("La integración ERP no está configurada con un endpoint HTTPS y credencial.",
                StatusCodes.Status503ServiceUnavailable);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri)
        {
            Content = JsonContent.Create(inspection)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExternalIntegrationException("La integración ERP agotó el tiempo de espera.",
                StatusCodes.Status504GatewayTimeout);
        }
        catch (HttpRequestException exception)
        {
            throw new ExternalIntegrationException("No se pudo conectar con la integración ERP.",
                StatusCodes.Status502BadGateway, exception);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalIntegrationException("La integración ERP rechazó la inspección.",
                    StatusCodes.Status502BadGateway);
            }

            var acknowledgement = await response.Content.ReadFromJsonAsync<ErpAcknowledgement>(
                cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(acknowledgement?.Reference))
            {
                throw new ExternalIntegrationException("La respuesta ERP debe incluir un campo reference.",
                    StatusCodes.Status502BadGateway);
            }

            return new ErpSubmissionResult(acknowledgement.Reference, DateTimeOffset.UtcNow);
        }
    }

    private sealed record ErpAcknowledgement(string? Reference);
}