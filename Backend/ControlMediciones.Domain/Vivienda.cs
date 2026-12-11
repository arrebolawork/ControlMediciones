namespace ControlMediciones.Domain;

public sealed class Vivienda : Entity
{
    private Vivienda()
    {
    }

    public Vivienda(Guid manoId, int planta, string puerta)
    {
        if (manoId == Guid.Empty)
        {
            throw new ArgumentException("La mano es obligatoria.", nameof(manoId));
        }

        ManoId = manoId;
        Planta = planta;
        Puerta = Required(puerta, nameof(puerta), 20);
    }

    public Guid ManoId { get; private set; }

    public int Planta { get; private set; }

    public string Puerta { get; private set; } = string.Empty;

    public Mano? Mano { get; private set; }

    public ICollection<Habitacion> Habitaciones { get; private set; } = new List<Habitacion>();

    public void Actualizar(int planta, string puerta)
    {
        Planta = planta;
        Puerta = Required(puerta, nameof(puerta), 20);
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