using ControlMediciones.Application.Common;
using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Works;

public sealed record ObraDto(
    Guid Id,
    string Nombre,
    string? Cliente,
    string? Direccion,
    DateOnly? FechaInicio,
    DateOnly? FechaLimiteEntrega,
    EstadoObra Estado,
    string? Observaciones,
    int PortalCount,
    int ViviendaCount);

public sealed record ObraFilters(string? Search, string? Cliente, EstadoObra? Estado, int Page, int PageSize);

public interface IObrasRepository
{
    Task<PagedResult<ObraDto>> GetPageAsync(ObraFilters filters, CancellationToken cancellationToken);

    Task<ObraDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Obra?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Obra obra, CancellationToken cancellationToken);

    void Remove(Obra obra);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record GetObrasQuery(string? Search, string? Cliente, EstadoObra? Estado, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<ObraDto>>;

public sealed class GetObrasQueryValidator : AbstractValidator<GetObrasQuery>
{
    public GetObrasQueryValidator()
    {
        RuleFor(query => query.Search).MaximumLength(160);
        RuleFor(query => query.Cliente).MaximumLength(160);
        RuleFor(query => query.Estado).Must(estado => !estado.HasValue || Enum.IsDefined(estado.Value));
        RuleFor(query => query.Page).InclusiveBetween(1, 100_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetObrasQueryHandler(IObrasRepository repository)
    : IRequestHandler<GetObrasQuery, PagedResult<ObraDto>>
{
    public Task<PagedResult<ObraDto>> Handle(GetObrasQuery request, CancellationToken cancellationToken) =>
        repository.GetPageAsync(new ObraFilters(request.Search, request.Cliente, request.Estado,
            request.Page, request.PageSize), cancellationToken);
}

public sealed record GetObraQuery(Guid Id) : IRequest<ObraDto?>;

public sealed class GetObraQueryValidator : AbstractValidator<GetObraQuery>
{
    public GetObraQueryValidator() => RuleFor(query => query.Id).NotEmpty();
}

public sealed class GetObraQueryHandler(IObrasRepository repository) : IRequestHandler<GetObraQuery, ObraDto?>
{
    public Task<ObraDto?> Handle(GetObraQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);
}

public sealed record CreateObraCommand(
    string Nombre,
    string? Cliente,
    string? Direccion,
    DateOnly? FechaInicio,
    DateOnly? FechaLimiteEntrega,
    string? Observaciones) : IRequest<ObraDto>;

public sealed class CreateObraCommandValidator : AbstractValidator<CreateObraCommand>
{
    public CreateObraCommandValidator()
    {
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Cliente).MaximumLength(160);
        RuleFor(command => command.Direccion).MaximumLength(300);
        RuleFor(command => command.Observaciones).MaximumLength(2000);
        RuleFor(command => command.FechaLimiteEntrega).Must((command, fechaLimite) =>
                fechaLimite is null || command.FechaInicio is null || fechaLimite >= command.FechaInicio)
            .WithMessage("La fecha límite no puede ser anterior a la fecha de inicio.");
    }
}

public sealed class CreateObraCommandHandler(IObrasRepository repository)
    : IRequestHandler<CreateObraCommand, ObraDto>
{
    public async Task<ObraDto> Handle(CreateObraCommand request, CancellationToken cancellationToken)
    {
        var obra = new Obra(request.Nombre, request.Cliente, request.Direccion,
            request.FechaInicio, request.FechaLimiteEntrega, request.Observaciones);
        await repository.AddAsync(obra, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return (await repository.GetByIdAsync(obra.Id, cancellationToken))!;
    }
}

public sealed record UpdateObraCommand(
    Guid Id,
    string Nombre,
    string? Cliente,
    string? Direccion,
    DateOnly? FechaInicio,
    DateOnly? FechaLimiteEntrega,
    EstadoObra Estado,
    string? Observaciones) : IRequest<ObraDto?>;

public sealed class UpdateObraCommandValidator : AbstractValidator<UpdateObraCommand>
{
    public UpdateObraCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Nombre).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Cliente).MaximumLength(160);
        RuleFor(command => command.Direccion).MaximumLength(300);
        RuleFor(command => command.Estado).IsInEnum();
        RuleFor(command => command.Observaciones).MaximumLength(2000);
        RuleFor(command => command.FechaLimiteEntrega).Must((command, fechaLimite) =>
                fechaLimite is null || command.FechaInicio is null || fechaLimite >= command.FechaInicio)
            .WithMessage("La fecha límite no puede ser anterior a la fecha de inicio.");
    }
}

public sealed class UpdateObraCommandHandler(IObrasRepository repository)
    : IRequestHandler<UpdateObraCommand, ObraDto?>
{
    public async Task<ObraDto?> Handle(UpdateObraCommand request, CancellationToken cancellationToken)
    {
        var obra = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (obra is null)
        {
            return null;
        }

        obra.Actualizar(request.Nombre, request.Cliente, request.Direccion, request.FechaInicio,
            request.FechaLimiteEntrega, request.Estado, request.Observaciones);
        await repository.SaveChangesAsync(cancellationToken);
        return await repository.GetByIdAsync(request.Id, cancellationToken);
    }
}

public sealed record DeleteObraCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteObraCommandValidator : AbstractValidator<DeleteObraCommand>
{
    public DeleteObraCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class DeleteObraCommandHandler(IObrasRepository repository)
    : IRequestHandler<DeleteObraCommand, bool>
{
    public async Task<bool> Handle(DeleteObraCommand request, CancellationToken cancellationToken)
    {
        var obra = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (obra is null)
        {
            return false;
        }

        repository.Remove(obra);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}