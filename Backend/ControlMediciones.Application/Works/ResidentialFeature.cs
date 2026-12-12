using ControlMediciones.Application.Common;
using ControlMediciones.Application.Inspections;
using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Works;

public sealed record GetPortalesQuery(Guid ObraId) : IRequest<IReadOnlyList<PortalDto>?>;

public sealed class GetPortalesQueryValidator : AbstractValidator<GetPortalesQuery>
{
    public GetPortalesQueryValidator() => RuleFor(query => query.ObraId).NotEmpty();
}

public sealed class GetPortalesQueryHandler(IObrasRepository obras, IResidentialRepository residential)
    : IRequestHandler<GetPortalesQuery, IReadOnlyList<PortalDto>?>
{
    public async Task<IReadOnlyList<PortalDto>?> Handle(GetPortalesQuery request, CancellationToken cancellationToken)
    {
        if (!await obras.ExistsAsync(request.ObraId, cancellationToken))
        {
            return null;
        }

        return await residential.GetPortalesByObraAsync(request.ObraId, cancellationToken);
    }
}

public sealed record CreatePortalCommand(Guid ObraId, string Nombre, string? Observaciones)
    : IRequest<PortalDto?>;

public sealed class CreatePortalCommandValidator : AbstractValidator<CreatePortalCommand>
{
    public CreatePortalCommandValidator()
    {
        RuleFor(command => command.ObraId).NotEmpty();
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Observaciones).MaximumLength(1000);
    }
}

public sealed class CreatePortalCommandHandler(IObrasRepository obras, IResidentialRepository residential)
    : IRequestHandler<CreatePortalCommand, PortalDto?>
{
    public async Task<PortalDto?> Handle(CreatePortalCommand request, CancellationToken cancellationToken)
    {
        if (!await obras.ExistsAsync(request.ObraId, cancellationToken))
        {
            return null;
        }

        var portal = new Portal(request.ObraId, request.Nombre, request.Observaciones);
        await residential.AddPortalAsync(portal, cancellationToken);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetPortalDtoAsync(portal.Id, cancellationToken);
    }
}

public sealed record UpdatePortalCommand(Guid Id, string Nombre, string? Observaciones) : IRequest<PortalDto?>;

public sealed class UpdatePortalCommandValidator : AbstractValidator<UpdatePortalCommand>
{
    public UpdatePortalCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Observaciones).MaximumLength(1000);
    }
}

public sealed class UpdatePortalCommandHandler(IResidentialRepository residential)
    : IRequestHandler<UpdatePortalCommand, PortalDto?>
{
    public async Task<PortalDto?> Handle(UpdatePortalCommand request, CancellationToken cancellationToken)
    {
        var portal = await residential.GetPortalTrackedAsync(request.Id, cancellationToken);
        if (portal is null)
        {
            return null;
        }

        portal.Actualizar(request.Nombre, request.Observaciones);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetPortalDtoAsync(portal.Id, cancellationToken);
    }
}

public sealed record GetPortalQuery(Guid Id) : IRequest<PortalDto?>;

public sealed class GetPortalQueryValidator : AbstractValidator<GetPortalQuery>
{
    public GetPortalQueryValidator() => RuleFor(query => query.Id).NotEmpty();
}

public sealed class GetPortalQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetPortalQuery, PortalDto?>
{
    public Task<PortalDto?> Handle(GetPortalQuery request, CancellationToken cancellationToken) =>
        residential.GetPortalDtoAsync(request.Id, cancellationToken);
}

public sealed record GetManosQuery(Guid PortalId) : IRequest<IReadOnlyList<ManoDto>?>;

public sealed class GetManosQueryValidator : AbstractValidator<GetManosQuery>
{
    public GetManosQueryValidator() => RuleFor(query => query.PortalId).NotEmpty();
}

public sealed class GetManosQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetManosQuery, IReadOnlyList<ManoDto>?>
{
    public async Task<IReadOnlyList<ManoDto>?> Handle(GetManosQuery request, CancellationToken cancellationToken)
    {
        if (!await residential.PortalExistsAsync(request.PortalId, cancellationToken))
        {
            return null;
        }

        return await residential.GetManosByPortalAsync(request.PortalId, cancellationToken);
    }
}

public sealed record CreateManoCommand(Guid PortalId, string Nombre, int NumeroHabitacionesPredeterminado)
    : IRequest<ManoDto?>;

public sealed class CreateManoCommandValidator : AbstractValidator<CreateManoCommand>
{
    public CreateManoCommandValidator()
    {
        RuleFor(command => command.PortalId).NotEmpty();
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(command => command.NumeroHabitacionesPredeterminado).InclusiveBetween(1, 20);
    }
}

public sealed class CreateManoCommandHandler(IResidentialRepository residential)
    : IRequestHandler<CreateManoCommand, ManoDto?>
{
    public async Task<ManoDto?> Handle(CreateManoCommand request, CancellationToken cancellationToken)
    {
        if (!await residential.PortalExistsAsync(request.PortalId, cancellationToken))
        {
            return null;
        }

        var planta = await residential.GetOrCreateDefaultPlantaAsync(request.PortalId, cancellationToken);
        if (planta is null)
        {
            return null;
        }

        var mano = new Mano(planta.Id, request.Nombre, request.NumeroHabitacionesPredeterminado);
        await residential.AddManoAsync(mano, cancellationToken);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetManoDtoAsync(mano.Id, cancellationToken);
    }
}

public sealed record UpdateManoCommand(Guid Id, string Nombre, int NumeroHabitacionesPredeterminado)
    : IRequest<ManoDto?>;

public sealed class UpdateManoCommandValidator : AbstractValidator<UpdateManoCommand>
{
    public UpdateManoCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(command => command.NumeroHabitacionesPredeterminado).InclusiveBetween(1, 20);
    }
}

public sealed class UpdateManoCommandHandler(IResidentialRepository residential)
    : IRequestHandler<UpdateManoCommand, ManoDto?>
{
    public async Task<ManoDto?> Handle(UpdateManoCommand request, CancellationToken cancellationToken)
    {
        var mano = await residential.GetManoTrackedAsync(request.Id, cancellationToken);
        if (mano is null)
        {
            return null;
        }

        mano.Actualizar(request.Nombre, request.NumeroHabitacionesPredeterminado);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetManoDtoAsync(mano.Id, cancellationToken);
    }
}

public sealed record GetManoQuery(Guid Id) : IRequest<ManoDto?>;

public sealed class GetManoQueryValidator : AbstractValidator<GetManoQuery>
{
    public GetManoQueryValidator() => RuleFor(query => query.Id).NotEmpty();
}

public sealed class GetManoQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetManoQuery, ManoDto?>
{
    public Task<ManoDto?> Handle(GetManoQuery request, CancellationToken cancellationToken) =>
        residential.GetManoDtoAsync(request.Id, cancellationToken);
}

public sealed record GetViviendasByObraQuery(
    Guid ObraId,
    string? Search,
    EstadoVivienda? Estado,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ViviendaDto>?>;

public sealed class GetViviendasByObraQueryValidator : AbstractValidator<GetViviendasByObraQuery>
{
    public GetViviendasByObraQueryValidator()
    {
        RuleFor(query => query.ObraId).NotEmpty();
        RuleFor(query => query.Search).MaximumLength(80);
        RuleFor(query => query.Estado).Must(estado => !estado.HasValue || Enum.IsDefined(estado.Value));
        RuleFor(query => query.Page).InclusiveBetween(1, 100_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetViviendasByObraQueryHandler(IObrasRepository obras, IResidentialRepository residential)
    : IRequestHandler<GetViviendasByObraQuery, PagedResult<ViviendaDto>?>
{
    public async Task<PagedResult<ViviendaDto>?> Handle(GetViviendasByObraQuery request,
        CancellationToken cancellationToken)
    {
        if (!await obras.ExistsAsync(request.ObraId, cancellationToken))
        {
            return null;
        }

        return await residential.GetViviendasByObraAsync(request.ObraId,
            new ViviendaFilters(request.Search, request.Estado, request.Page, request.PageSize), cancellationToken);
    }
}

public sealed record GetViviendasByPortalQuery(
    Guid PortalId,
    string? Search,
    EstadoVivienda? Estado,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ViviendaDto>?>;

public sealed class GetViviendasByPortalQueryValidator : AbstractValidator<GetViviendasByPortalQuery>
{
    public GetViviendasByPortalQueryValidator()
    {
        RuleFor(query => query.PortalId).NotEmpty();
        RuleFor(query => query.Search).MaximumLength(80);
        RuleFor(query => query.Estado).Must(estado => !estado.HasValue || Enum.IsDefined(estado.Value));
        RuleFor(query => query.Page).InclusiveBetween(1, 100_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetViviendasByPortalQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetViviendasByPortalQuery, PagedResult<ViviendaDto>?>
{
    public async Task<PagedResult<ViviendaDto>?> Handle(GetViviendasByPortalQuery request,
        CancellationToken cancellationToken)
    {
        if (!await residential.PortalExistsAsync(request.PortalId, cancellationToken))
        {
            return null;
        }

        return await residential.GetViviendasByPortalAsync(request.PortalId,
            new ViviendaFilters(request.Search, request.Estado, request.Page, request.PageSize), cancellationToken);
    }
}

public sealed record GetViviendasByManoQuery(
    Guid ManoId,
    string? Search,
    EstadoVivienda? Estado,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ViviendaDto>?>;

public sealed class GetViviendasByManoQueryValidator : AbstractValidator<GetViviendasByManoQuery>
{
    public GetViviendasByManoQueryValidator()
    {
        RuleFor(query => query.ManoId).NotEmpty();
        RuleFor(query => query.Search).MaximumLength(80);
        RuleFor(query => query.Estado).Must(estado => !estado.HasValue || Enum.IsDefined(estado.Value));
        RuleFor(query => query.Page).InclusiveBetween(1, 100_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetViviendasByManoQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetViviendasByManoQuery, PagedResult<ViviendaDto>?>
{
    public async Task<PagedResult<ViviendaDto>?> Handle(GetViviendasByManoQuery request,
        CancellationToken cancellationToken)
    {
        if (!await residential.ManoExistsAsync(request.ManoId, cancellationToken))
        {
            return null;
        }

        return await residential.GetViviendasByManoAsync(request.ManoId,
            new ViviendaFilters(request.Search, request.Estado, request.Page, request.PageSize), cancellationToken);
    }
}

public sealed record CreateViviendaCommand(Guid ManoId, int Planta, string Puerta, string? Observaciones)
    : IRequest<ViviendaDto?>;

public sealed class CreateViviendaCommandValidator : AbstractValidator<CreateViviendaCommand>
{
    public CreateViviendaCommandValidator()
    {
        RuleFor(command => command.ManoId).NotEmpty();
        RuleFor(command => command.Puerta).NotEmpty().MaximumLength(20);
        RuleFor(command => command.Observaciones).MaximumLength(2000);
    }
}

public sealed class CreateViviendaCommandHandler(IResidentialRepository residential)
    : IRequestHandler<CreateViviendaCommand, ViviendaDto?>
{
    public async Task<ViviendaDto?> Handle(CreateViviendaCommand request, CancellationToken cancellationToken)
    {
        var mano = await residential.GetManoTrackedAsync(request.ManoId, cancellationToken);
        if (mano is null)
        {
            return null;
        }

        mano = await residential.GetOrCreateManoForPlantaAsync(mano.Id, request.Planta, cancellationToken);
        if (mano is null)
        {
            return null;
        }

        var vivienda = new Vivienda(mano.Id, request.Puerta, request.Observaciones);
        vivienda.EstablecerHabitaciones(Enumerable.Range(1, mano.NumeroHabitacionesPredeterminado)
            .Select(index => $"Habitación {index}"));
        await residential.AddViviendaAsync(vivienda, cancellationToken);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetViviendaDtoAsync(vivienda.Id, cancellationToken);
    }
}

public sealed record GetViviendaQuery(Guid Id) : IRequest<ViviendaDto?>;

public sealed class GetViviendaQueryValidator : AbstractValidator<GetViviendaQuery>
{
    public GetViviendaQueryValidator() => RuleFor(query => query.Id).NotEmpty();
}

public sealed class GetViviendaQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetViviendaQuery, ViviendaDto?>
{
    public Task<ViviendaDto?> Handle(GetViviendaQuery request, CancellationToken cancellationToken) =>
        residential.GetViviendaDtoAsync(request.Id, cancellationToken);
}

public sealed record UpdateViviendaCommand(
    Guid Id,
    int Planta,
    string Puerta,
    EstadoVivienda Estado,
    string? Observaciones) : IRequest<ViviendaDto?>;

public sealed class UpdateViviendaCommandValidator : AbstractValidator<UpdateViviendaCommand>
{
    public UpdateViviendaCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Puerta).NotEmpty().MaximumLength(20);
        RuleFor(command => command.Estado).IsInEnum();
        RuleFor(command => command.Observaciones).MaximumLength(2000);
    }
}

public sealed class UpdateViviendaCommandHandler(IResidentialRepository residential)
    : IRequestHandler<UpdateViviendaCommand, ViviendaDto?>
{
    public async Task<ViviendaDto?> Handle(UpdateViviendaCommand request, CancellationToken cancellationToken)
    {
        var vivienda = await residential.GetViviendaTrackedAsync(request.Id, cancellationToken);
        if (vivienda is null)
        {
            return null;
        }

        var mano = await residential.GetOrCreateManoForPlantaAsync(vivienda.ManoId, request.Planta,
            cancellationToken);
        if (mano is null)
        {
            return null;
        }

        vivienda.ReasignarMano(mano.Id);
        vivienda.Actualizar(request.Puerta, request.Estado, request.Observaciones);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetViviendaDtoAsync(vivienda.Id, cancellationToken);
    }
}

public sealed record GetHabitacionesQuery(Guid ViviendaId) : IRequest<IReadOnlyList<HabitacionDto>?>;

public sealed class GetHabitacionesQueryValidator : AbstractValidator<GetHabitacionesQuery>
{
    public GetHabitacionesQueryValidator() => RuleFor(query => query.ViviendaId).NotEmpty();
}

public sealed class GetHabitacionesQueryHandler(IResidentialRepository residential)
    : IRequestHandler<GetHabitacionesQuery, IReadOnlyList<HabitacionDto>?>
{
    public async Task<IReadOnlyList<HabitacionDto>?> Handle(GetHabitacionesQuery request,
        CancellationToken cancellationToken)
    {
        if (!await residential.ViviendaExistsAsync(request.ViviendaId, cancellationToken))
        {
            return null;
        }

        return await residential.GetHabitacionesAsync(request.ViviendaId, cancellationToken);
    }
}

public sealed record UpdateHabitacionesCommand(Guid ViviendaId, IReadOnlyList<ConfiguracionHabitacion> Habitaciones)
    : IRequest<IReadOnlyList<HabitacionDto>?>;

public sealed class UpdateHabitacionesCommandValidator : AbstractValidator<UpdateHabitacionesCommand>
{
    public UpdateHabitacionesCommandValidator()
    {
        RuleFor(command => command.ViviendaId).NotEmpty();
        RuleFor(command => command.Habitaciones).NotNull()
            .Must(habitaciones => habitaciones is { Count: >= 1 and <= 20 })
            .WithMessage("Cada vivienda debe tener entre 1 y 20 habitaciones.");
        RuleForEach(command => command.Habitaciones).ChildRules(habitacion =>
        {
            habitacion.RuleFor(item => item.Nombre).NotEmpty().MaximumLength(80);
            habitacion.RuleFor(item => item.TipoHabitacionId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty);
        });
        RuleFor(command => command.Habitaciones)
            .Must(habitaciones => habitaciones is not null
                && habitaciones.Select(item => item.Nombre).Distinct(StringComparer.OrdinalIgnoreCase).Count() == habitaciones.Count)
            .WithMessage("Los nombres de las habitaciones no pueden repetirse.");
    }
}

public sealed class UpdateHabitacionesCommandHandler(
    IResidentialRepository residential,
    INormativaRepository normativa)
    : IRequestHandler<UpdateHabitacionesCommand, IReadOnlyList<HabitacionDto>?>
{
    public async Task<IReadOnlyList<HabitacionDto>?> Handle(UpdateHabitacionesCommand request,
        CancellationToken cancellationToken)
    {
        var tipoIds = request.Habitaciones.Where(habitacion => habitacion.TipoHabitacionId.HasValue)
            .Select(habitacion => habitacion.TipoHabitacionId!.Value).Distinct().ToArray();
        foreach (var tipoId in tipoIds)
        {
            var tipo = await normativa.GetTipoHabitacionTrackedAsync(tipoId, cancellationToken);
            if (tipo is null || !tipo.Activo)
            {
                throw new ValidationException("Todas las habitaciones deben usar tipos activos.");
            }
        }

        var vivienda = await residential.GetViviendaTrackedAsync(request.ViviendaId, cancellationToken);
        if (vivienda is null)
        {
            return null;
        }

        vivienda.EstablecerHabitaciones(request.Habitaciones);
        residential.AddHabitaciones(vivienda.Habitaciones);
        await residential.SaveChangesAsync(cancellationToken);
        return await residential.GetHabitacionesAsync(vivienda.Id, cancellationToken);
    }
}

public sealed record DeletePortalCommand(Guid Id) : IRequest<bool>;

public sealed class DeletePortalCommandValidator : AbstractValidator<DeletePortalCommand>
{
    public DeletePortalCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class DeletePortalCommandHandler(IResidentialRepository residential)
    : IRequestHandler<DeletePortalCommand, bool>
{
    public async Task<bool> Handle(DeletePortalCommand request, CancellationToken cancellationToken)
    {
        var portal = await residential.GetPortalTrackedAsync(request.Id, cancellationToken);
        if (portal is null)
        {
            return false;
        }

        await residential.RemovePortalAsync(portal);
        await residential.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed record DeleteManoCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteManoCommandValidator : AbstractValidator<DeleteManoCommand>
{
    public DeleteManoCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class DeleteManoCommandHandler(IResidentialRepository residential)
    : IRequestHandler<DeleteManoCommand, bool>
{
    public async Task<bool> Handle(DeleteManoCommand request, CancellationToken cancellationToken)
    {
        var mano = await residential.GetManoTrackedAsync(request.Id, cancellationToken);
        if (mano is null)
        {
            return false;
        }

        await residential.RemoveManoAsync(mano);
        await residential.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed record DeleteViviendaCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteViviendaCommandValidator : AbstractValidator<DeleteViviendaCommand>
{
    public DeleteViviendaCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class DeleteViviendaCommandHandler(IResidentialRepository residential)
    : IRequestHandler<DeleteViviendaCommand, bool>
{
    public async Task<bool> Handle(DeleteViviendaCommand request, CancellationToken cancellationToken)
    {
        var vivienda = await residential.GetViviendaTrackedAsync(request.Id, cancellationToken);
        if (vivienda is null)
        {
            return false;
        }

        await residential.RemoveViviendaAsync(vivienda);
        await residential.SaveChangesAsync(cancellationToken);
        return true;
    }
}