namespace ControlMediciones.Application.Works;

public sealed record NotaObraDto(Guid Id, Guid ObraId, string Autor, string Contenido, DateTimeOffset FechaUtc);

public interface INotasObraRepository
{
    Task<IReadOnlyList<NotaObraDto>?> GetByObraAsync(Guid obraId, CancellationToken cancellationToken);

    Task<NotaObraDto?> CreateAsync(Guid obraId, string autorId, string autor, string contenido,
        CancellationToken cancellationToken);
}