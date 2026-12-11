namespace ControlMediciones.Domain;

public sealed class Habitacion : Entity
{
    private Habitacion()
    {
    }

    public Habitacion(Guid viviendaId, string nombre, Guid? tipoHabitacionId = null)
    {
        if (viviendaId == Guid.Empty)
        {
            throw new ArgumentException("La vivienda es obligatoria.", nameof(viviendaId));
        }

        ViviendaId = viviendaId;
        Nombre = Required(nombre, nameof(nombre), 80);
        EstablecerTipoHabitacion(tipoHabitacionId);
    }

    public Guid ViviendaId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public Guid? TipoHabitacionId { get; private set; }

    public Vivienda? Vivienda { get; private set; }

    public TipoHabitacion? TipoHabitacion { get; private set; }

    public void ActualizarNombre(string nombre)
    {
        Nombre = Required(nombre, nameof(nombre), 80);
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    public void Actualizar(string nombre, Guid? tipoHabitacionId)
    {
        var nombreNormalizado = Required(nombre, nameof(nombre), 80);
        Nombre = nombreNormalizado;
        EstablecerTipoHabitacion(tipoHabitacionId);
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private void EstablecerTipoHabitacion(Guid? tipoHabitacionId)
    {
        if (tipoHabitacionId == Guid.Empty)
        {
            throw new ArgumentException("El tipo de habitación debe ser válido.", nameof(tipoHabitacionId));
        }

        TipoHabitacionId = tipoHabitacionId;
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