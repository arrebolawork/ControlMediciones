namespace ControlMediciones.Domain;

public sealed class TipoHabitacion : Entity
{
    private TipoHabitacion()
    {
    }

    public TipoHabitacion(string codigo, string nombre)
    {
        Codigo = Required(codigo, nameof(codigo), 40).ToUpperInvariant();
        Nombre = Required(nombre, nameof(nombre), 100);
        Activo = true;
    }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public ICollection<Habitacion> Habitaciones { get; private set; } = new List<Habitacion>();

    public void Actualizar(string codigo, string nombre, bool activo)
    {
        var codigoNormalizado = Required(codigo, nameof(codigo), 40).ToUpperInvariant();
        var nombreNormalizado = Required(nombre, nameof(nombre), 100);
        Codigo = codigoNormalizado;
        Nombre = nombreNormalizado;
        Activo = activo;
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