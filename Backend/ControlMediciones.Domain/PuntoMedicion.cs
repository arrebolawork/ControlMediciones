namespace ControlMediciones.Domain;

public sealed class PuntoMedicion : Entity
{
    private PuntoMedicion()
    {
    }

    public PuntoMedicion(string codigo, string nombre, TipoPuntoMedicion tipo, string unidad,
        Guid? tipoHabitacionId = null)
    {
        EstablecerDatos(codigo, nombre, tipo, unidad, tipoHabitacionId);
        Activo = true;
    }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public TipoPuntoMedicion Tipo { get; private set; }

    public string Unidad { get; private set; } = string.Empty;

    public Guid? TipoHabitacionId { get; private set; }

    public bool Activo { get; private set; }

    public ICollection<ReglaNormativa> Reglas { get; private set; } = new List<ReglaNormativa>();

    public TipoHabitacion? TipoHabitacion { get; private set; }

    public void Actualizar(string codigo, string nombre, TipoPuntoMedicion tipo, string unidad, bool activo,
        Guid? tipoHabitacionId)
    {
        EstablecerDatos(codigo, nombre, tipo, unidad, tipoHabitacionId);
        Activo = activo;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private void EstablecerDatos(string codigo, string nombre, TipoPuntoMedicion tipo, string unidad,
        Guid? tipoHabitacionId)
    {
        if (!Enum.IsDefined(tipo))
        {
            throw new ArgumentOutOfRangeException(nameof(tipo));
        }

        if (tipoHabitacionId == Guid.Empty)
        {
            throw new ArgumentException("El tipo de habitación debe ser válido.", nameof(tipoHabitacionId));
        }

        var codigoNormalizado = Required(codigo, nameof(codigo), 40).ToUpperInvariant();
        var nombreNormalizado = Required(nombre, nameof(nombre), 120);
        var unidadNormalizada = Required(unidad, nameof(unidad), 24);

        Codigo = codigoNormalizado;
        Nombre = nombreNormalizado;
        Tipo = tipo;
        Unidad = unidadNormalizada;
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