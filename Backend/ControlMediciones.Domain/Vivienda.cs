namespace ControlMediciones.Domain;

public sealed class Vivienda : Entity
{
    private Vivienda()
    {
    }

    public Vivienda(Guid manoId, int planta, string puerta, string? observaciones = null)
    {
        if (manoId == Guid.Empty)
        {
            throw new ArgumentException("La mano es obligatoria.", nameof(manoId));
        }

        ManoId = manoId;
        Planta = planta;
        Puerta = Required(puerta, nameof(puerta), 20);
        Estado = EstadoVivienda.Activa;
        Observaciones = Optional(observaciones, 2000);
    }

    public Guid ManoId { get; private set; }

    public int Planta { get; private set; }

    public string Puerta { get; private set; } = string.Empty;

    public EstadoVivienda Estado { get; private set; }

    public string? Observaciones { get; private set; }

    public Mano? Mano { get; private set; }

    public ICollection<Habitacion> Habitaciones { get; private set; } = new List<Habitacion>();

    public void Actualizar(int planta, string puerta, EstadoVivienda estado, string? observaciones)
    {
        if (!Enum.IsDefined(estado))
        {
            throw new ArgumentOutOfRangeException(nameof(estado));
        }

        var puertaNormalizada = Required(puerta, nameof(puerta), 20);
        var observacionesNormalizadas = Optional(observaciones, 2000);
        Planta = planta;
        Puerta = puertaNormalizada;
        Estado = estado;
        Observaciones = observacionesNormalizadas;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    public void EstablecerHabitaciones(IEnumerable<string> nombres)
    {
        ArgumentNullException.ThrowIfNull(nombres);
        var nombresNormalizados = nombres.Select(nombre => Required(nombre, nameof(nombres), 80)).ToArray();
        if (nombresNormalizados.Length is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(nombres), "Cada vivienda debe tener entre 1 y 20 habitaciones.");
        }

        if (nombresNormalizados.Distinct(StringComparer.OrdinalIgnoreCase).Count() != nombresNormalizados.Length)
        {
            throw new ArgumentException("Los nombres de las habitaciones no pueden repetirse.", nameof(nombres));
        }

        Habitaciones.Clear();
        foreach (var nombre in nombresNormalizados)
        {
            Habitaciones.Add(new Habitacion(Id, nombre));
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