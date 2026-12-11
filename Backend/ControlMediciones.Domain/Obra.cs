namespace ControlMediciones.Domain;

public sealed class Obra : Entity
{
    private Obra()
    {
    }

    public Obra(string nombre, string? cliente = null, string? direccion = null,
        DateOnly? fechaInicio = null, DateOnly? fechaLimiteEntrega = null, string? observaciones = null)
    {
        Nombre = Required(nombre, nameof(nombre), 160);
        Cliente = Optional(cliente, 160);
        Direccion = Optional(direccion, 300);
        ValidarFechas(fechaInicio, fechaLimiteEntrega);
        FechaInicio = fechaInicio;
        FechaLimiteEntrega = fechaLimiteEntrega;
        Estado = EstadoObra.Planificada;
        Observaciones = Optional(observaciones, 2000);
    }

    public string Nombre { get; private set; } = string.Empty;

    public string? Cliente { get; private set; }

    public string? Direccion { get; private set; }

    public DateOnly? FechaInicio { get; private set; }

    public DateOnly? FechaLimiteEntrega { get; private set; }

    public EstadoObra Estado { get; private set; }

    public string? Observaciones { get; private set; }

    public ICollection<Portal> Portales { get; private set; } = new List<Portal>();

    public void Actualizar(string nombre, string? cliente, string? direccion,
        DateOnly? fechaInicio, DateOnly? fechaLimiteEntrega, EstadoObra estado, string? observaciones)
    {
        if (!Enum.IsDefined(estado))
        {
            throw new ArgumentOutOfRangeException(nameof(estado));
        }

        ValidarFechas(fechaInicio, fechaLimiteEntrega);
        var observacionesNormalizadas = Optional(observaciones, 2000);
        Nombre = Required(nombre, nameof(nombre), 160);
        Cliente = Optional(cliente, 160);
        Direccion = Optional(direccion, 300);
        FechaInicio = fechaInicio;
        FechaLimiteEntrega = fechaLimiteEntrega;
        Estado = estado;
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

    private static void ValidarFechas(DateOnly? fechaInicio, DateOnly? fechaLimiteEntrega)
    {
        if (fechaInicio.HasValue && fechaLimiteEntrega.HasValue && fechaLimiteEntrega < fechaInicio)
        {
            throw new ArgumentException("La fecha límite no puede ser anterior a la fecha de inicio.", nameof(fechaLimiteEntrega));
        }
    }
}