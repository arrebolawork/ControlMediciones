namespace ControlMediciones.Domain;

public sealed class Portal : Entity
{
    private Portal()
    {
    }

    public Portal(Guid obraId, string nombre, string? observaciones = null)
    {
        if (obraId == Guid.Empty)
        {
            throw new ArgumentException("La obra es obligatoria.", nameof(obraId));
        }

        ObraId = obraId;
        Nombre = Required(nombre, nameof(nombre), 80);
        Observaciones = Optional(observaciones, 1000);
    }

    public Guid ObraId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Observaciones { get; private set; }

    public Obra? Obra { get; private set; }

    public ICollection<Escalera> Escaleras { get; private set; } = new List<Escalera>();

    public void Actualizar(string nombre, string? observaciones)
    {
        var nombreNormalizado = Required(nombre, nameof(nombre), 80);
        var observacionesNormalizadas = Optional(observaciones, 1000);
        Nombre = nombreNormalizado;
        Observaciones = observacionesNormalizadas;

        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private static string Required(string value, string parameter, int maxLength)
    {
        var result = value?.Trim();
        if (string.IsNullOrWhiteSpace(result) || result.Length > maxLength)
        {
            throw new ArgumentException($"El valor debe tener entre 1 y {maxLength} caracteres.", parameter);
        }

        return result;
    }

    private static string? Optional(string? value, int maxLength)
    {
        var result = value?.Trim();
        if (result?.Length > maxLength)
        {
            throw new ArgumentException($"El valor no puede superar {maxLength} caracteres.", nameof(value));
        }

        return string.IsNullOrEmpty(result) ? null : result;
    }
}