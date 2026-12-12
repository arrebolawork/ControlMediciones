namespace ControlMediciones.Domain;

public sealed class Vivienda : Entity
{
    private Vivienda()
    {
    }

    public Vivienda(Guid manoId, string puerta, string? observaciones = null)
    {
        if (manoId == Guid.Empty)
        {
            throw new ArgumentException("La mano es obligatoria.", nameof(manoId));
        }

        ManoId = manoId;
        Puerta = Required(puerta, nameof(puerta), 20);
        Estado = EstadoVivienda.Activa;
        Observaciones = Optional(observaciones, 2000);
    }

    public Guid ManoId { get; private set; }

    public string Puerta { get; private set; } = string.Empty;

    public EstadoVivienda Estado { get; private set; }

    public string? Observaciones { get; private set; }

    public Mano? Mano { get; private set; }

    public ICollection<Habitacion> Habitaciones { get; private set; } = new List<Habitacion>();

    public void Actualizar(string puerta, EstadoVivienda estado, string? observaciones)
    {
        if (!Enum.IsDefined(estado))
        {
            throw new ArgumentOutOfRangeException(nameof(estado));
        }

        var puertaNormalizada = Required(puerta, nameof(puerta), 20);
        var observacionesNormalizadas = Optional(observaciones, 2000);
        Puerta = puertaNormalizada;
        Estado = estado;
        Observaciones = observacionesNormalizadas;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    public void ReasignarMano(Guid manoId)
    {
        if (manoId == Guid.Empty)
        {
            throw new ArgumentException("La mano es obligatoria.", nameof(manoId));
        }

        ManoId = manoId;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    public void EstablecerHabitaciones(IEnumerable<string> nombres)
    {
        ArgumentNullException.ThrowIfNull(nombres);
        var tiposExistentes = Habitaciones.ToDictionary(habitacion => habitacion.Nombre,
            habitacion => habitacion.TipoHabitacionId, StringComparer.OrdinalIgnoreCase);
        var configuraciones = nombres.Select(nombre =>
        {
            var nombreNormalizado = Required(nombre, nameof(nombres), 80);
            return new ConfiguracionHabitacion(nombreNormalizado, tiposExistentes.GetValueOrDefault(nombreNormalizado));
        }).ToArray();

        EstablecerHabitaciones(configuraciones);
    }

    public void EstablecerHabitaciones(IEnumerable<ConfiguracionHabitacion> configuraciones)
    {
        ArgumentNullException.ThrowIfNull(configuraciones);
        var habitacionesNormalizadas = configuraciones.Select(configuracion =>
        {
            ArgumentNullException.ThrowIfNull(configuracion);
            if (configuracion.TipoHabitacionId == Guid.Empty)
            {
                throw new ArgumentException("El tipo de habitación debe ser válido.", nameof(configuraciones));
            }

            return new ConfiguracionHabitacion(
                Required(configuracion.Nombre, nameof(configuraciones), 80), configuracion.TipoHabitacionId);
        }).ToArray();

        if (habitacionesNormalizadas.Length is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(configuraciones), "Cada vivienda debe tener entre 1 y 20 habitaciones.");
        }

        if (habitacionesNormalizadas.Select(habitacion => habitacion.Nombre)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count() != habitacionesNormalizadas.Length)
        {
            throw new ArgumentException("Los nombres de las habitaciones no pueden repetirse.", nameof(configuraciones));
        }

        Habitaciones.Clear();
        foreach (var habitacion in habitacionesNormalizadas)
        {
            Habitaciones.Add(new Habitacion(Id, habitacion.Nombre, habitacion.TipoHabitacionId));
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