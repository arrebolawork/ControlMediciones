using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Inspections;

public sealed record GetTiposHabitacionQuery : IRequest<IReadOnlyList<TipoHabitacionDto>>;

public sealed class GetTiposHabitacionQueryHandler(INormativaRepository repository)
    : IRequestHandler<GetTiposHabitacionQuery, IReadOnlyList<TipoHabitacionDto>>
{
    public Task<IReadOnlyList<TipoHabitacionDto>> Handle(GetTiposHabitacionQuery request,
        CancellationToken cancellationToken) => repository.GetTiposHabitacionAsync(cancellationToken);
}

public sealed record CreateTipoHabitacionCommand(string Codigo, string Nombre) : IRequest<TipoHabitacionDto>;

public sealed class CreateTipoHabitacionCommandValidator : AbstractValidator<CreateTipoHabitacionCommand>
{
    public CreateTipoHabitacionCommandValidator()
    {
        RuleFor(command => command.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateTipoHabitacionCommandHandler(INormativaRepository repository)
    : IRequestHandler<CreateTipoHabitacionCommand, TipoHabitacionDto>
{
    public async Task<TipoHabitacionDto> Handle(CreateTipoHabitacionCommand request,
        CancellationToken cancellationToken)
    {
        var tipo = new TipoHabitacion(request.Codigo, request.Nombre);
        await repository.AddTipoHabitacionAsync(tipo, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return (await repository.GetTipoHabitacionDtoAsync(tipo.Id, cancellationToken))!;
    }
}

public sealed record UpdateTipoHabitacionCommand(Guid Id, string Codigo, string Nombre, bool Activo)
    : IRequest<TipoHabitacionDto?>;

public sealed class UpdateTipoHabitacionCommandValidator : AbstractValidator<UpdateTipoHabitacionCommand>
{
    public UpdateTipoHabitacionCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateTipoHabitacionCommandHandler(INormativaRepository repository)
    : IRequestHandler<UpdateTipoHabitacionCommand, TipoHabitacionDto?>
{
    public async Task<TipoHabitacionDto?> Handle(UpdateTipoHabitacionCommand request,
        CancellationToken cancellationToken)
    {
        var tipo = await repository.GetTipoHabitacionTrackedAsync(request.Id, cancellationToken);
        if (tipo is null)
        {
            return null;
        }

        tipo.Actualizar(request.Codigo, request.Nombre, request.Activo);
        await repository.SaveChangesAsync(cancellationToken);
        return await repository.GetTipoHabitacionDtoAsync(tipo.Id, cancellationToken);
    }
}

public sealed record GetPuntosMedicionQuery : IRequest<IReadOnlyList<PuntoMedicionDto>>;

public sealed class GetPuntosMedicionQueryHandler(INormativaRepository repository)
    : IRequestHandler<GetPuntosMedicionQuery, IReadOnlyList<PuntoMedicionDto>>
{
    public Task<IReadOnlyList<PuntoMedicionDto>> Handle(GetPuntosMedicionQuery request,
        CancellationToken cancellationToken) => repository.GetPuntosMedicionAsync(cancellationToken);
}

public sealed record CreatePuntoMedicionCommand(
    string Codigo,
    string Nombre,
    TipoPuntoMedicion Tipo,
    string Unidad,
    Guid? TipoHabitacionId) : IRequest<PuntoMedicionDto>;

public sealed class CreatePuntoMedicionCommandValidator : AbstractValidator<CreatePuntoMedicionCommand>
{
    public CreatePuntoMedicionCommandValidator()
    {
        RuleFor(command => command.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Tipo).IsInEnum();
        RuleFor(command => command.Unidad).NotEmpty().MaximumLength(24);
    }
}

public sealed class CreatePuntoMedicionCommandHandler(INormativaRepository repository)
    : IRequestHandler<CreatePuntoMedicionCommand, PuntoMedicionDto>
{
    public async Task<PuntoMedicionDto> Handle(CreatePuntoMedicionCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TipoHabitacionId.HasValue)
        {
            var tipo = await repository.GetTipoHabitacionTrackedAsync(request.TipoHabitacionId.Value,
                cancellationToken);
            if (tipo is null || !tipo.Activo)
            {
                throw new ValidationException("El tipo de habitación no existe o está inactivo.");
            }
        }

        var punto = new PuntoMedicion(request.Codigo, request.Nombre, request.Tipo, request.Unidad,
            request.TipoHabitacionId);
        await repository.AddPuntoMedicionAsync(punto, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return (await repository.GetPuntoMedicionDtoAsync(punto.Id, cancellationToken))!;
    }
}

public sealed record UpdatePuntoMedicionCommand(
    Guid Id,
    string Codigo,
    string Nombre,
    TipoPuntoMedicion Tipo,
    string Unidad,
    Guid? TipoHabitacionId,
    bool Activo) : IRequest<PuntoMedicionDto?>;

public sealed class UpdatePuntoMedicionCommandValidator : AbstractValidator<UpdatePuntoMedicionCommand>
{
    public UpdatePuntoMedicionCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Tipo).IsInEnum();
        RuleFor(command => command.Unidad).NotEmpty().MaximumLength(24);
    }
}

public sealed class UpdatePuntoMedicionCommandHandler(INormativaRepository repository)
    : IRequestHandler<UpdatePuntoMedicionCommand, PuntoMedicionDto?>
{
    public async Task<PuntoMedicionDto?> Handle(UpdatePuntoMedicionCommand request,
        CancellationToken cancellationToken)
    {
        var punto = await repository.GetPuntoMedicionTrackedAsync(request.Id, cancellationToken);
        if (punto is null)
        {
            return null;
        }

        if (request.TipoHabitacionId.HasValue)
        {
            var tipo = await repository.GetTipoHabitacionTrackedAsync(request.TipoHabitacionId.Value,
                cancellationToken);
            if (tipo is null || !tipo.Activo)
            {
                throw new ValidationException("El tipo de habitación no existe o está inactivo.");
            }
        }

        punto.Actualizar(request.Codigo, request.Nombre, request.Tipo, request.Unidad, request.Activo,
            request.TipoHabitacionId);
        await repository.SaveChangesAsync(cancellationToken);
        return await repository.GetPuntoMedicionDtoAsync(punto.Id, cancellationToken);
    }
}

public sealed record CreateVersionNormativaRule(Guid PuntoMedicionId, decimal Minimo, string Unidad, bool Obligatoria);

public sealed record CreateVersionNormativaCommand(
    string Codigo,
    string Nombre,
    DateOnly VigenteDesde,
    DateOnly? VigenteHasta,
    IReadOnlyList<CreateVersionNormativaRule> Reglas) : IRequest<VersionNormativaDto>;

public sealed class CreateVersionNormativaCommandValidator : AbstractValidator<CreateVersionNormativaCommand>
{
    public CreateVersionNormativaCommandValidator()
    {
        RuleFor(command => command.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(160);
        RuleFor(command => command.VigenteHasta).Must((command, end) => !end.HasValue || end.Value >= command.VigenteDesde)
            .WithMessage("La fecha final de vigencia no puede ser anterior a la fecha inicial.");
        RuleFor(command => command.Reglas).NotNull().Must(reglas => reglas is { Count: <= 200 })
            .WithMessage("La versión admite hasta 200 reglas.");
        RuleForEach(command => command.Reglas).ChildRules(rule =>
        {
            rule.RuleFor(item => item.PuntoMedicionId).NotEmpty();
            rule.RuleFor(item => item.Minimo).InclusiveBetween(0, 1_000_000);
            rule.RuleFor(item => item.Unidad).NotEmpty().MaximumLength(24);
        });
        RuleFor(command => command.Reglas)
            .Must(reglas => reglas is not null
                && reglas.Select(rule => rule.PuntoMedicionId).Distinct().Count() == reglas.Count)
            .WithMessage("No puede repetirse un punto de medición en una versión.");
    }
}

public sealed class CreateVersionNormativaCommandHandler(INormativaRepository repository)
    : IRequestHandler<CreateVersionNormativaCommand, VersionNormativaDto>
{
    public async Task<VersionNormativaDto> Handle(CreateVersionNormativaCommand request,
        CancellationToken cancellationToken)
    {
        if (await repository.ExisteCodigoVersionNormativaAsync(request.Codigo, null, cancellationToken))
        {
            throw new ValidationException("Ya existe una versión con ese código.");
        }

        var version = new VersionNormativa(request.Codigo, request.Nombre, request.VigenteDesde,
            request.VigenteHasta);
        foreach (var input in request.Reglas)
        {
            var punto = await repository.GetPuntoMedicionTrackedAsync(input.PuntoMedicionId, cancellationToken);
            if (punto is null || !punto.Activo)
            {
                throw new ValidationException("Todas las reglas deben referenciar puntos de medición activos.");
            }

            version.AgregarRegla(new ReglaNormativa(version.Id, punto.Id, input.Minimo,
                input.Unidad, input.Obligatoria));
        }

        await repository.AddVersionNormativaAsync(version, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return (await repository.GetVersionNormativaDtoAsync(version.Id, cancellationToken))!;
    }
}

public sealed record GetVersionesNormativaQuery : IRequest<IReadOnlyList<VersionNormativaDto>>;

public sealed class GetVersionesNormativaQueryHandler(INormativaRepository repository)
    : IRequestHandler<GetVersionesNormativaQuery, IReadOnlyList<VersionNormativaDto>>
{
    public Task<IReadOnlyList<VersionNormativaDto>> Handle(GetVersionesNormativaQuery request,
        CancellationToken cancellationToken) => repository.GetVersionesNormativaAsync(cancellationToken);
}

public sealed record GetReglasVersionQuery(Guid VersionId) : IRequest<IReadOnlyList<ReglaNormativaDto>?>;

public sealed class GetReglasVersionQueryValidator : AbstractValidator<GetReglasVersionQuery>
{
    public GetReglasVersionQueryValidator() => RuleFor(query => query.VersionId).NotEmpty();
}

public sealed class GetReglasVersionQueryHandler(INormativaRepository repository)
    : IRequestHandler<GetReglasVersionQuery, IReadOnlyList<ReglaNormativaDto>?>
{
    public Task<IReadOnlyList<ReglaNormativaDto>?> Handle(GetReglasVersionQuery request,
        CancellationToken cancellationToken) => repository.GetReglasVersionAsync(request.VersionId, cancellationToken);
}

public sealed record AddReglaNormativaCommand(
    Guid VersionNormativaId,
    Guid PuntoMedicionId,
    decimal Minimo,
    string Unidad,
    bool Obligatoria) : IRequest<ReglaNormativaDto?>;

public sealed class AddReglaNormativaCommandValidator : AbstractValidator<AddReglaNormativaCommand>
{
    public AddReglaNormativaCommandValidator()
    {
        RuleFor(command => command.VersionNormativaId).NotEmpty();
        RuleFor(command => command.PuntoMedicionId).NotEmpty();
        RuleFor(command => command.Minimo).InclusiveBetween(0, 1_000_000);
        RuleFor(command => command.Unidad).NotEmpty().MaximumLength(24);
    }
}

public sealed class AddReglaNormativaCommandHandler(INormativaRepository repository)
    : IRequestHandler<AddReglaNormativaCommand, ReglaNormativaDto?>
{
    public async Task<ReglaNormativaDto?> Handle(AddReglaNormativaCommand request,
        CancellationToken cancellationToken)
    {
        var version = await repository.GetVersionNormativaTrackedAsync(request.VersionNormativaId,
            cancellationToken);
        if (version is null)
        {
            return null;
        }

        if (version.Estado != EstadoVersionNormativa.Borrador)
        {
            throw new ValidationException("Solo se pueden añadir reglas a una versión en borrador.");
        }

        var point = await repository.GetPuntoMedicionTrackedAsync(request.PuntoMedicionId, cancellationToken);
        if (point is null || !point.Activo)
        {
            throw new ValidationException("El punto de medición no existe o está inactivo.");
        }

        var rule = new ReglaNormativa(version.Id, point.Id, request.Minimo, request.Unidad, request.Obligatoria);
        version.AgregarRegla(rule);
        await repository.AddReglaNormativaAsync(rule, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        var rules = await repository.GetReglasVersionAsync(version.Id, cancellationToken);
        return rules?.SingleOrDefault(item => item.Id == rule.Id);
    }
}

public sealed record UpdateReglaNormativaCommand(Guid Id, decimal Minimo, string Unidad, bool Obligatoria)
    : IRequest<ReglaNormativaDto?>;

public sealed class UpdateReglaNormativaCommandValidator : AbstractValidator<UpdateReglaNormativaCommand>
{
    public UpdateReglaNormativaCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Minimo).InclusiveBetween(0, 1_000_000);
        RuleFor(command => command.Unidad).NotEmpty().MaximumLength(24);
    }
}

public sealed class UpdateReglaNormativaCommandHandler(INormativaRepository repository)
    : IRequestHandler<UpdateReglaNormativaCommand, ReglaNormativaDto?>
{
    public async Task<ReglaNormativaDto?> Handle(UpdateReglaNormativaCommand request,
        CancellationToken cancellationToken)
    {
        var regla = await repository.GetReglaNormativaTrackedAsync(request.Id, cancellationToken);
        if (regla is null)
        {
            return null;
        }

        if (regla.VersionNormativa?.Estado != EstadoVersionNormativa.Borrador)
        {
            throw new ValidationException("Solo se pueden modificar reglas de una versión en borrador.");
        }

        regla.Actualizar(request.Minimo, request.Unidad, request.Obligatoria);
        await repository.SaveChangesAsync(cancellationToken);
        var reglas = await repository.GetReglasVersionAsync(regla.VersionNormativaId, cancellationToken);
        return reglas?.SingleOrDefault(item => item.Id == regla.Id);
    }
}

public sealed record ActivarVersionNormativaCommand(Guid Id) : IRequest<VersionNormativaDto?>;

public sealed class ActivarVersionNormativaCommandValidator : AbstractValidator<ActivarVersionNormativaCommand>
{
    public ActivarVersionNormativaCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class ActivarVersionNormativaCommandHandler(INormativaRepository repository)
    : IRequestHandler<ActivarVersionNormativaCommand, VersionNormativaDto?>
{
    public async Task<VersionNormativaDto?> Handle(ActivarVersionNormativaCommand request,
        CancellationToken cancellationToken)
    {
        var version = await repository.GetVersionNormativaTrackedAsync(request.Id, cancellationToken);
        if (version is null)
        {
            return null;
        }

        if (version.Estado == EstadoVersionNormativa.Archivada)
        {
            throw new ValidationException("Una versión archivada no se puede activar.");
        }

        var versions = await repository.GetVersionesNormativaAsync(cancellationToken);
        if (versions.Any(existing => existing.Id != version.Id
            && existing.Estado == EstadoVersionNormativa.Vigente
            && SeSolapan(version.VigenteDesde, version.VigenteHasta, existing.VigenteDesde, existing.VigenteHasta)))
        {
            throw new ValidationException("La vigencia se solapa con otra versión normativa activa.");
        }

        version.Activar();
        await repository.SaveChangesAsync(cancellationToken);
        return await repository.GetVersionNormativaDtoAsync(version.Id, cancellationToken);
    }

    private static bool SeSolapan(DateOnly inicio1, DateOnly? fin1, DateOnly inicio2, DateOnly? fin2) =>
        (!fin1.HasValue || fin1.Value >= inicio2) && (!fin2.HasValue || fin2.Value >= inicio1);
}

public sealed record UpdateVersionNormativaCommand(
    Guid Id,
    string Codigo,
    string Nombre,
    DateOnly VigenteDesde,
    DateOnly? VigenteHasta) : IRequest<VersionNormativaDto?>;

public sealed class UpdateVersionNormativaCommandValidator : AbstractValidator<UpdateVersionNormativaCommand>
{
    public UpdateVersionNormativaCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(160);
        RuleFor(command => command.VigenteHasta).Must((command, end) => !end.HasValue || end.Value >= command.VigenteDesde)
            .WithMessage("La fecha final de vigencia no puede ser anterior a la fecha inicial.");
    }
}

public sealed class UpdateVersionNormativaCommandHandler(INormativaRepository repository)
    : IRequestHandler<UpdateVersionNormativaCommand, VersionNormativaDto?>
{
    public async Task<VersionNormativaDto?> Handle(UpdateVersionNormativaCommand request,
        CancellationToken cancellationToken)
    {
        var version = await repository.GetVersionNormativaTrackedAsync(request.Id, cancellationToken);
        if (version is null)
        {
            return null;
        }

        if (await repository.ExisteCodigoVersionNormativaAsync(request.Codigo, request.Id, cancellationToken))
        {
            throw new ValidationException("Ya existe otra versión con ese código.");
        }

        if (version.Estado == EstadoVersionNormativa.Vigente)
        {
            var versions = await repository.GetVersionesNormativaAsync(cancellationToken);
            if (versions.Any(existing => existing.Id != version.Id
                && existing.Estado == EstadoVersionNormativa.Vigente
                && SeSolapan(request.VigenteDesde, request.VigenteHasta,
                    existing.VigenteDesde, existing.VigenteHasta)))
            {
                throw new ValidationException("La vigencia se solapa con otra versión normativa activa.");
            }
        }

        version.Actualizar(request.Codigo, request.Nombre, request.VigenteDesde, request.VigenteHasta);
        await repository.SaveChangesAsync(cancellationToken);
        return await repository.GetVersionNormativaDtoAsync(version.Id, cancellationToken);
    }

    private static bool SeSolapan(DateOnly inicio1, DateOnly? fin1, DateOnly inicio2, DateOnly? fin2) =>
        (!fin1.HasValue || fin1.Value >= inicio2) && (!fin2.HasValue || fin2.Value >= inicio1);
}

public sealed record ArchivarVersionNormativaCommand(Guid Id) : IRequest<VersionNormativaDto?>;

public sealed class ArchivarVersionNormativaCommandValidator : AbstractValidator<ArchivarVersionNormativaCommand>
{
    public ArchivarVersionNormativaCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class ArchivarVersionNormativaCommandHandler(INormativaRepository repository)
    : IRequestHandler<ArchivarVersionNormativaCommand, VersionNormativaDto?>
{
    public async Task<VersionNormativaDto?> Handle(ArchivarVersionNormativaCommand request,
        CancellationToken cancellationToken)
    {
        var version = await repository.GetVersionNormativaTrackedAsync(request.Id, cancellationToken);
        if (version is null)
        {
            return null;
        }

        version.Archivar();
        await repository.SaveChangesAsync(cancellationToken);
        return await repository.GetVersionNormativaDtoAsync(version.Id, cancellationToken);
    }
}

public sealed record GetNormativaVigenteQuery(DateOnly Fecha) : IRequest<VersionNormativaDto?>;

public sealed class GetNormativaVigenteQueryHandler(INormativaRepository repository)
    : IRequestHandler<GetNormativaVigenteQuery, VersionNormativaDto?>
{
    public async Task<VersionNormativaDto?> Handle(GetNormativaVigenteQuery request,
        CancellationToken cancellationToken)
    {
        var version = await repository.GetVersionNormativaAplicableAsync(request.Fecha, cancellationToken);
        return version is null ? null : new VersionNormativaDto(version.Id, version.Codigo,
            version.Nombre, version.VigenteDesde, version.VigenteHasta, version.Estado, version.Reglas.Count);
    }
}