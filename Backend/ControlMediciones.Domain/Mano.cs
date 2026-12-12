namespace ControlMediciones.Domain;

public sealed class Mano : Entity
{
    private Mano()
    {
    }

    public Mano(Guid plantaId, string nombre, int numeroHabitacionesPredeterminado)
    {
        if (plantaId == Guid.Empty)
        {
            throw new ArgumentException("La planta es obligatoria.", nameof(plantaId));
        }

        PlantaId = plantaId;
        Nombre = Required(nombre, nameof(nombre), 80);
        NumeroHabitacionesPredeterminado = ValidarNumeroHabitaciones(numeroHabitacionesPredeterminado);
    }

    public Guid PlantaId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public int NumeroHabitacionesPredeterminado { get; private set; }

    public Planta? Planta { get; private set; }

    public ICollection<Vivienda> Viviendas { get; private set; } = new List<Vivienda>();

    public ICollection<ComposicionHabitacionMano> ComposicionHabitaciones { get; private set; } =
        new List<ComposicionHabitacionMano>();

    public void Actualizar(string nombre, int numeroHabitacionesPredeterminado)
    {
        var nombreNormalizado = Required(nombre, nameof(nombre), 80);
        var habitacionesValidadas = ValidarNumeroHabitaciones(numeroHabitacionesPredeterminado);
        Nombre = nombreNormalizado;
        NumeroHabitacionesPredeterminado = habitacionesValidadas;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private static int ValidarNumeroHabitaciones(int cantidad)
    {
        if (cantidad is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad), "El número de habitaciones debe estar entre 1 y 20.");
        }

        return cantidad;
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