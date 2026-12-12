using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Works;

public sealed record GetChecklistPuestaMarchaQuery(Guid ViviendaId)
    : IRequest<IReadOnlyList<TareaPuestaMarchaDto>?>;

public sealed class GetChecklistPuestaMarchaQueryValidator : AbstractValidator<GetChecklistPuestaMarchaQuery>
{
    public GetChecklistPuestaMarchaQueryValidator() => RuleFor(query => query.ViviendaId).NotEmpty();
}

public sealed class GetChecklistPuestaMarchaQueryHandler(IPuestaMarchaRepository repository)
    : IRequestHandler<GetChecklistPuestaMarchaQuery, IReadOnlyList<TareaPuestaMarchaDto>?>
{
    public async Task<IReadOnlyList<TareaPuestaMarchaDto>?> Handle(GetChecklistPuestaMarchaQuery request,
        CancellationToken cancellationToken)
    {
        var estados = await repository.GetEstadosAsync(request.ViviendaId, cancellationToken);
        return estados is null
            ? null
            : CatalogoPuestaMarcha.Tareas
                .Select(tarea => new TareaPuestaMarchaDto(tarea.Clave, tarea.Titulo,
                    estados.GetValueOrDefault(tarea.Clave)))
                .ToArray();
    }
}

public sealed record ActualizarTareaPuestaMarchaCommand(Guid ViviendaId, string Clave, bool Completada)
    : IRequest<bool>;

public sealed class ActualizarTareaPuestaMarchaCommandValidator : AbstractValidator<ActualizarTareaPuestaMarchaCommand>
{
    public ActualizarTareaPuestaMarchaCommandValidator()
    {
        RuleFor(command => command.ViviendaId).NotEmpty();
        RuleFor(command => command.Clave).NotEmpty().Must(CatalogoPuestaMarcha.Contiene)
            .WithMessage("La tarea de puesta en marcha no es válida.");
    }
}

public sealed class ActualizarTareaPuestaMarchaCommandHandler(IPuestaMarchaRepository repository)
    : IRequestHandler<ActualizarTareaPuestaMarchaCommand, bool>
{
    public Task<bool> Handle(ActualizarTareaPuestaMarchaCommand request, CancellationToken cancellationToken) =>
        repository.ActualizarEstadoAsync(request.ViviendaId, request.Clave, request.Completada, cancellationToken);
}