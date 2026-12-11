namespace ControlMediciones.Domain;

public sealed class Portal : Entity
{
    private Portal()
    {
    }

    public Portal(Guid obraId, string nombre)
    {
        if (obraId == Guid.Empty)
        {
            throw new ArgumentException("La obra es obligatoria.", nameof(obraId));
        }

        ObraId = obraId;
        Nombre = Required(nombre, nameof(nombre), 80);
    }

    public Guid ObraId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Observaciones { get; private set; }

    public Obra? Obra { get; private set; }

    public ICollection<Mano> Manos { get; private set; } = new List<Mano>();

    public void Actualizar(string nombre, string? observaciones)
    {
        Nombre = Required(nombre, nameof(nombre), 80);
        Observaciones = observaciones?.Trim();
        if (Observaciones?.Length > 1000)
        {
            throw new ArgumentException("Las observaciones no pueden superar 1000 caracteres.", nameof(observaciones));
        }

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
}