using ControlMediciones.Application.Common;
using ControlMediciones.Application.Inspections;
using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Reporting;

public sealed record ErpSubmissionResult(string ReferenciaExterna, DateTimeOffset EnviadoEnUtc);

public interface IErpAdapter
{
    Task<ErpSubmissionResult> SendInspectionAsync(InspeccionDto inspection, string idempotencyKey,
        CancellationToken cancellationToken);
}

public sealed record ExportarInspeccionErpCommand(Guid InspeccionId, string ActorId)
    : IRequest<ErpSubmissionResult?>;

public sealed class ExportarInspeccionErpCommandValidator : AbstractValidator<ExportarInspeccionErpCommand>
{
    public ExportarInspeccionErpCommandValidator()
    {
        RuleFor(command => command.InspeccionId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty().MaximumLength(256);
    }
}

public sealed class ExportarInspeccionErpCommandHandler(
    IInspectionRepository inspections,
    IErpAdapter erpAdapter)
    : IRequestHandler<ExportarInspeccionErpCommand, ErpSubmissionResult?>
{
    public async Task<ErpSubmissionResult?> Handle(ExportarInspeccionErpCommand request,
        CancellationToken cancellationToken)
    {
        var inspection = await inspections.GetInspeccionDtoAsync(request.InspeccionId, cancellationToken);
        if (inspection is null)
        {
            return null;
        }

        var idempotencyKey = $"inspection:{inspection.Id:N}:revision:{inspection.Revision}";
        try
        {
            var result = await erpAdapter.SendInspectionAsync(inspection, idempotencyKey, cancellationToken);
            await inspections.AddAuditEntryAsync(new AuditEntry(nameof(Inspeccion), inspection.Id,
                request.ActorId, "EnviarERP", "ResultadoEnvio", null, result.ReferenciaExterna,
                DateTimeOffset.UtcNow), cancellationToken);
            await inspections.SaveChangesAsync(cancellationToken);
            return result;
        }
        catch (ExternalIntegrationException)
        {
            await inspections.AddAuditEntryAsync(new AuditEntry(nameof(Inspeccion), inspection.Id,
                request.ActorId, "EnviarERP", "ResultadoEnvio", null, "Error",
                DateTimeOffset.UtcNow), cancellationToken);
            await inspections.SaveChangesAsync(cancellationToken);
            throw;
        }
    }
}