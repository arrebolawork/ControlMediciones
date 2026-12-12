using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Works;

public sealed record GetNotasObraQuery(Guid ObraId) : IRequest<IReadOnlyList<NotaObraDto>?>;

public sealed class GetNotasObraQueryValidator : AbstractValidator<GetNotasObraQuery>
{
    public GetNotasObraQueryValidator() => RuleFor(query => query.ObraId).NotEmpty();
}

public sealed class GetNotasObraQueryHandler(INotasObraRepository repository)
    : IRequestHandler<GetNotasObraQuery, IReadOnlyList<NotaObraDto>?>
{
    public Task<IReadOnlyList<NotaObraDto>?> Handle(GetNotasObraQuery request, CancellationToken cancellationToken) =>
        repository.GetByObraAsync(request.ObraId, cancellationToken);
}

public sealed record CrearNotaObraCommand(Guid ObraId, string AutorId, string Autor, string Contenido)
    : IRequest<NotaObraDto?>;

public sealed class CrearNotaObraCommandValidator : AbstractValidator<CrearNotaObraCommand>
{
    public CrearNotaObraCommandValidator()
    {
        RuleFor(command => command.ObraId).NotEmpty();
        RuleFor(command => command.AutorId).NotEmpty().MaximumLength(256);
        RuleFor(command => command.Autor).NotEmpty().MaximumLength(256);
        RuleFor(command => command.Contenido).NotEmpty()
            .Must(contenido => !string.IsNullOrWhiteSpace(contenido))
            .WithMessage("La nota no puede estar vacía.")
            .MaximumLength(2000);
    }
}

public sealed class CrearNotaObraCommandHandler(INotasObraRepository repository)
    : IRequestHandler<CrearNotaObraCommand, NotaObraDto?>
{
    public Task<NotaObraDto?> Handle(CrearNotaObraCommand request, CancellationToken cancellationToken) =>
        repository.CreateAsync(request.ObraId, request.AutorId, request.Autor, request.Contenido, cancellationToken);
}