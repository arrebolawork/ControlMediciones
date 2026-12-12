namespace ControlMediciones.Domain;

public sealed class NotaObra : Entity
{
    private NotaObra()
    {
    }

    public NotaObra(Guid obraId, string autorId, string autor, string contenido)
    {
        if (obraId == Guid.Empty)
        {
            throw new ArgumentException("La obra es obligatoria.", nameof(obraId));
        }

        ObraId = obraId;
        AutorId = Required(autorId, nameof(autorId), 256);
        Autor = Required(autor, nameof(autor), 256);
        Contenido = Required(contenido, nameof(contenido), 2000);
    }

    public Guid ObraId { get; private set; }

    public string AutorId { get; private set; } = string.Empty;

    public string Autor { get; private set; } = string.Empty;

    public string Contenido { get; private set; } = string.Empty;

    private static string Required(string value, string parameter, int maxLength)
    {
        var result = value?.Trim();
        if (string.IsNullOrWhiteSpace(result) || result.Length > maxLength)
        {
            throw new ArgumentException($"El valor debe tener entre 1 y {maxLength} caracteres.", parameter);
        }

        return result;
    }
}