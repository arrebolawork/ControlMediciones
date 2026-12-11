using ControlMediciones.Domain;
using ControlMediciones.Application.Works;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Inspections;

public sealed record GetInspeccionesByViviendaQuery(Guid ViviendaId)
    : IRequest<IReadOnlyList<InspeccionListDto>?>;

public sealed class GetInspeccionesByViviendaQueryValidator : AbstractValidator<GetInspeccionesByViviendaQuery>
{
    public GetInspeccionesByViviendaQueryValidator() => RuleFor(query => query.ViviendaId).NotEmpty();
}

public sealed class GetInspeccionesByViviendaQueryHandler(
    IResidentialRepository residential,
    IInspectionRepository inspections)
    : IRequestHandler<GetInspeccionesByViviendaQuery, IReadOnlyList<InspeccionListDto>?>
{
    public async Task<IReadOnlyList<InspeccionListDto>?> Handle(GetInspeccionesByViviendaQuery request,
        CancellationToken cancellationToken)
    {
        if (!await residential.ViviendaExistsAsync(request.ViviendaId, cancellationToken))
        {
            return null;
        }

        return await inspections.GetInspeccionesByViviendaAsync(request.ViviendaId, cancellationToken);
    }
}

public sealed record GetInspeccionesByTecnicoQuery(string TecnicoId)
    : IRequest<IReadOnlyList<InspeccionListDto>>;

public sealed class GetInspeccionesByTecnicoQueryValidator : AbstractValidator<GetInspeccionesByTecnicoQuery>
{
    public GetInspeccionesByTecnicoQueryValidator() => RuleFor(query => query.TecnicoId).NotEmpty().MaximumLength(256);
}

public sealed class GetInspeccionesByTecnicoQueryHandler(IInspectionRepository inspections)
    : IRequestHandler<GetInspeccionesByTecnicoQuery, IReadOnlyList<InspeccionListDto>>
{
    public Task<IReadOnlyList<InspeccionListDto>> Handle(GetInspeccionesByTecnicoQuery request,
        CancellationToken cancellationToken) =>
        inspections.GetInspeccionesByTecnicoAsync(request.TecnicoId, cancellationToken);
}

public sealed record CreateInspeccionCommand(Guid ViviendaId, DateOnly Fecha, string TecnicoId)
    : IRequest<InspeccionDto?>;

public sealed class CreateInspeccionCommandValidator : AbstractValidator<CreateInspeccionCommand>
{
    public CreateInspeccionCommandValidator()
    {
        RuleFor(command => command.ViviendaId).NotEmpty();
        RuleFor(command => command.TecnicoId).NotEmpty().MaximumLength(256);
    }
}

public sealed class CreateInspeccionCommandHandler(
    IResidentialRepository residential,
    INormativaRepository normativa,
    IInspectionRepository inspections)
    : IRequestHandler<CreateInspeccionCommand, InspeccionDto?>
{
    public async Task<InspeccionDto?> Handle(CreateInspeccionCommand request, CancellationToken cancellationToken)
    {
        var vivienda = await residential.GetViviendaTrackedAsync(request.ViviendaId, cancellationToken);
        if (vivienda is null)
        {
            return null;
        }

        if (vivienda.Habitaciones.Count == 0)
        {
            throw new ValidationException("No se puede inspeccionar una vivienda sin habitaciones.");
        }

        var version = await normativa.GetVersionNormativaAplicableAsync(request.Fecha, cancellationToken);
        if (version is null)
        {
            throw new ValidationException("No hay una versión normativa vigente para la fecha seleccionada.");
        }

        var inspectionId = Guid.NewGuid();
        var inspeccion = new Inspeccion(inspectionId, vivienda.Id, request.TecnicoId, request.Fecha,
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        var reglasGenerales = version.Reglas
            .Where(regla => regla.PuntoMedicion?.TipoHabitacionId is null)
            .ToArray();
        foreach (var regla in reglasGenerales)
        {
            var punto = regla.PuntoMedicion!;
            inspeccion.AgregarMedicion(new Medicion(inspeccion.Id, null, punto.Id,
                punto.Codigo, punto.Nombre, punto.Tipo, version.Codigo, regla.Minimo,
                regla.Unidad, regla.Obligatoria));
        }

        foreach (var habitacion in vivienda.Habitaciones)
        {
            var reglas = version.Reglas.Where(regla => regla.PuntoMedicion?.TipoHabitacionId.HasValue == true
                && regla.PuntoMedicion.TipoHabitacionId == habitacion.TipoHabitacionId);
            var reglasHabitacion = reglas.ToArray();
            if (reglasHabitacion.Length == 0 && reglasGenerales.Length == 0)
            {
                throw new ValidationException($"No hay reglas normativas aplicables a la habitación {habitacion.Nombre}.");
            }

            foreach (var regla in reglasHabitacion)
            {
                var punto = regla.PuntoMedicion!;
                inspeccion.AgregarMedicion(new Medicion(inspeccion.Id, habitacion.Id, punto.Id,
                    punto.Codigo, punto.Nombre, punto.Tipo, version.Codigo, regla.Minimo,
                    regla.Unidad, regla.Obligatoria));
            }
        }

        if (inspeccion.Mediciones.Count == 0)
        {
            throw new ValidationException("La normativa vigente no define puntos aplicables a las habitaciones de esta vivienda.");
        }

        inspeccion.RecalcularEstado(DateTimeOffset.UtcNow);
        await inspections.AddInspeccionAsync(inspeccion, cancellationToken);
        await inspections.AddAuditEntryAsync(new AuditEntry(nameof(Inspeccion), inspeccion.Id,
            request.TecnicoId, "Crear", "Estado", null, inspeccion.Estado.ToString(), DateTimeOffset.UtcNow),
            cancellationToken);
        await inspections.SaveChangesAsync(cancellationToken);
        return await inspections.GetInspeccionDtoAsync(inspeccion.Id, cancellationToken);
    }
}

public sealed record GetInspeccionQuery(Guid Id) : IRequest<InspeccionDto?>;

public sealed class GetInspeccionQueryValidator : AbstractValidator<GetInspeccionQuery>
{
    public GetInspeccionQueryValidator() => RuleFor(query => query.Id).NotEmpty();
}

public sealed class GetInspeccionQueryHandler(IInspectionRepository inspections)
    : IRequestHandler<GetInspeccionQuery, InspeccionDto?>
{
    public Task<InspeccionDto?> Handle(GetInspeccionQuery request, CancellationToken cancellationToken) =>
        inspections.GetInspeccionDtoAsync(request.Id, cancellationToken);
}

public sealed record UpdateMedicionCommand(Guid Id, decimal? Valor, string? Observaciones, string ActorId)
    : IRequest<InspeccionDto?>;

public sealed class UpdateMedicionCommandValidator : AbstractValidator<UpdateMedicionCommand>
{
    public UpdateMedicionCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty().MaximumLength(256);
        RuleFor(command => command.Valor).Must(value => !value.HasValue || value is >= 0 and <= 1_000_000);
        RuleFor(command => command.Observaciones).MaximumLength(2000);
    }
}

public sealed class UpdateMedicionCommandHandler(IInspectionRepository inspections)
    : IRequestHandler<UpdateMedicionCommand, InspeccionDto?>
{
    public async Task<InspeccionDto?> Handle(UpdateMedicionCommand request, CancellationToken cancellationToken)
    {
        var medicion = await inspections.GetMedicionTrackedAsync(request.Id, cancellationToken);
        if (medicion?.Inspeccion is null)
        {
            return null;
        }

        var inspeccion = medicion.Inspeccion;
        var estadoAnterior = inspeccion.Estado;
        var auditEntry = medicion.ActualizarValor(request.Valor, request.ActorId,
            request.Observaciones, DateTimeOffset.UtcNow);
        var estadoNuevo = inspeccion.RecalcularEstado(DateTimeOffset.UtcNow);
        inspeccion.IncrementarRevision(DateTimeOffset.UtcNow);
        await inspections.AddAuditEntryAsync(auditEntry, cancellationToken);

        if (estadoAnterior != estadoNuevo)
        {
            await inspections.AddAuditEntryAsync(new AuditEntry(nameof(Inspeccion), inspeccion.Id,
                request.ActorId, "Recalcular", "Estado", estadoAnterior.ToString(), estadoNuevo.ToString(),
                DateTimeOffset.UtcNow), cancellationToken);
        }

        await inspections.SaveChangesAsync(cancellationToken);
        return await inspections.GetInspeccionDtoAsync(inspeccion.Id, cancellationToken);
    }
}

public sealed record GetInspeccionAuditoriaQuery(Guid InspeccionId)
    : IRequest<IReadOnlyList<AuditEntryDto>?>;

public sealed class GetInspeccionAuditoriaQueryValidator : AbstractValidator<GetInspeccionAuditoriaQuery>
{
    public GetInspeccionAuditoriaQueryValidator() => RuleFor(query => query.InspeccionId).NotEmpty();
}

public sealed class GetInspeccionAuditoriaQueryHandler(IInspectionRepository inspections)
    : IRequestHandler<GetInspeccionAuditoriaQuery, IReadOnlyList<AuditEntryDto>?>
{
    public Task<IReadOnlyList<AuditEntryDto>?> Handle(GetInspeccionAuditoriaQuery request,
        CancellationToken cancellationToken) => inspections.GetAuditoriaAsync(request.InspeccionId, cancellationToken);
}