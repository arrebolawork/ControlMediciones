namespace ControlMediciones.Domain;

public sealed class Mano : Entity
{
    private Mano()
    {
    }

    public Mano(Guid portalId, string nombre, int numeroHabitacionesPredeterminado)
    {
        if (portalId == Guid.Empty)
        {
            throw new ArgumentException("El portal es obligatorio.", nameof(portalId));
        }

        PortalId = portalId;
        Nombre = Required(nombre, nameof(nombre), 80);
        EstablecerNumeroHabitaciones(numeroHabitacionesPredeterminado);
    }

    public Guid PortalId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public int NumeroHabitacionesPredeterminado { get; private set; }

    public Portal? Portal { get; private set; }

    public ICollection<Vivienda> Viviendas { get; private set; } = new List<Vivienda>();

    public void Actualizar(string nombre, int numeroHabitacionesPredeterminado)
    {
        Nombre = Required(nombre, nameof(nombre), 80);
        EstablecerNumeroHabitaciones(numeroHabitacionesPredeterminado);
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private void EstablecerNumeroHabitaciones(int cantidad)
    {
        if (cantidad is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad), "El número de habitaciones debe estar entre 1 y 20.");
        }

        NumeroHabitacionesPredeterminado = cantidad;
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