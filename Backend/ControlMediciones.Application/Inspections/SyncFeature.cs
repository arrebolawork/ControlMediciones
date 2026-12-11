using ControlMediciones.Application.Common;
using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Inspections;

public enum ResultadoSincronizacion
{
    Aplicada,
    Repetida,
    Conflicto,
    NoEncontrada
}

public sealed record SincronizarMedicionCommand(
    Guid OperationId,
    Guid InspectionId,
    Guid MeasurementId,
    int ExpectedRevision,
    decimal? Valor,
    string? Observaciones,
    string UserId) : IRequest<SincronizacionResult>;

public sealed record SincronizacionResult(
    ResultadoSincronizacion Resultado,
    Guid InspectionId,
    int RevisionActual,
    InspeccionDto? Inspeccion);

public sealed class SincronizarMedicionCommandValidator : AbstractValidator<SincronizarMedicionCommand>
{
    public SincronizarMedicionCommandValidator()
    {
        RuleFor(command => command.OperationId).NotEmpty();
        RuleFor(command => command.InspectionId).NotEmpty();
        RuleFor(command => command.MeasurementId).NotEmpty();
        RuleFor(command => command.ExpectedRevision).GreaterThanOrEqualTo(0);
        RuleFor(command => command.UserId).NotEmpty().MaximumLength(256);
        RuleFor(command => command.Valor).Must(value => !value.HasValue || value is >= 0 and <= 1_000_000);
        RuleFor(command => command.Observaciones).MaximumLength(2000);
    }
}

public sealed class SincronizarMedicionCommandHandler(IInspectionRepository inspections)
    : IRequestHandler<SincronizarMedicionCommand, SincronizacionResult>
{
    public async Task<SincronizacionResult> Handle(SincronizarMedicionCommand request,
        CancellationToken cancellationToken)
    {
        var existingOperation = await inspections.GetSyncOperationAsync(request.OperationId, request.UserId,
            cancellationToken);
        if (existingOperation is not null)
        {
            if (existingOperation.InspectionId != request.InspectionId)
            {
                return new SincronizacionResult(ResultadoSincronizacion.Conflicto,
                    request.InspectionId, existingOperation.ResultingRevision, null);
            }

            var replayedInspection = await inspections.GetInspeccionDtoAsync(request.InspectionId, cancellationToken);
            return new SincronizacionResult(ResultadoSincronizacion.Repetida, request.InspectionId,
                replayedInspection?.Revision ?? existingOperation.ResultingRevision, replayedInspection);
        }

        var inspection = await inspections.GetInspeccionTrackedAsync(request.InspectionId, cancellationToken);
        if (inspection is null)
        {
            return new SincronizacionResult(ResultadoSincronizacion.NoEncontrada, request.InspectionId, 0, null);
        }

        if (inspection.Revision != request.ExpectedRevision)
        {
            var current = await inspections.GetInspeccionDtoAsync(inspection.Id, cancellationToken);
            return new SincronizacionResult(ResultadoSincronizacion.Conflicto, inspection.Id,
                current?.Revision ?? inspection.Revision, current);
        }

        var measurement = inspection.Mediciones.SingleOrDefault(item => item.Id == request.MeasurementId);
        if (measurement is null)
        {
            return new SincronizacionResult(ResultadoSincronizacion.NoEncontrada, inspection.Id,
                inspection.Revision, null);
        }

        var now = DateTimeOffset.UtcNow;
        var previousStatus = inspection.Estado;
        var auditEntry = measurement.ActualizarValor(request.Valor, request.UserId, request.Observaciones, now);
        var newStatus = inspection.RecalcularEstado(now);
        var newRevision = inspection.IncrementarRevision(now);
        await inspections.AddAuditEntryAsync(auditEntry, cancellationToken);
        if (previousStatus != newStatus)
        {
            await inspections.AddAuditEntryAsync(new AuditEntry(nameof(Inspeccion), inspection.Id,
                request.UserId, "Sincronizar", "Estado", previousStatus.ToString(), newStatus.ToString(), now),
                cancellationToken);
        }

        await inspections.AddSyncOperationAsync(new OperacionSincronizacion(request.OperationId,
            request.UserId, inspection.Id, newRevision, now), cancellationToken);

        try
        {
            await inspections.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            var latest = await inspections.GetInspeccionDtoAsync(inspection.Id, cancellationToken);
            return new SincronizacionResult(ResultadoSincronizacion.Conflicto, inspection.Id,
                latest?.Revision ?? inspection.Revision, latest);
        }

        var updatedInspection = await inspections.GetInspeccionDtoAsync(inspection.Id, cancellationToken);
        return new SincronizacionResult(ResultadoSincronizacion.Aplicada, inspection.Id,
            updatedInspection?.Revision ?? newRevision, updatedInspection);
    }
}