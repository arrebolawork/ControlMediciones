namespace ControlMediciones.Domain;

public enum TipoNotificacion
{
    PlazoProximo,
    PlazoVencido,
    ResultadoDesfavorable
}

public sealed class Notificacion : Entity
{
    private Notificacion()
    {
    }

    public Notificacion(string usuarioId, string clave, TipoNotificacion tipo, string titulo,
        string mensaje, string ruta, DateTimeOffset creadaEnUtc)
    {
        if (creadaEnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(creadaEnUtc));
        }

        UsuarioId = Required(usuarioId, nameof(usuarioId), 256);
        Clave = Required(clave, nameof(clave), 160);
        if (!Enum.IsDefined(tipo))
        {
            throw new ArgumentOutOfRangeException(nameof(tipo));
        }

        Tipo = tipo;
        Titulo = Required(titulo, nameof(titulo), 160);
        Mensaje = Required(mensaje, nameof(mensaje), 1000);
        Ruta = ValidarRuta(ruta);
        CreadaEnUtc = creadaEnUtc;
        CreadaEnUtcTicks = creadaEnUtc.UtcDateTime.Ticks;
    }

    public string UsuarioId { get; private set; } = string.Empty;

    public string Clave { get; private set; } = string.Empty;

    public TipoNotificacion Tipo { get; private set; }

    public string Titulo { get; private set; } = string.Empty;

    public string Mensaje { get; private set; } = string.Empty;

    public string Ruta { get; private set; } = string.Empty;

    public DateTimeOffset CreadaEnUtc { get; private set; }

    public long CreadaEnUtcTicks { get; private set; }

    public DateTimeOffset? LeidaEnUtc { get; private set; }

    public void MarcarLeida(DateTimeOffset leidaEnUtc)
    {
        if (leidaEnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(leidaEnUtc));
        }

        LeidaEnUtc ??= leidaEnUtc;
        MarkUpdated(leidaEnUtc);
    }

    private static string ValidarRuta(string ruta)
    {
        var result = Required(ruta, nameof(ruta), 500);
        if (!result.StartsWith('/') || result.StartsWith("//", StringComparison.Ordinal))
        {
            throw new ArgumentException("La ruta debe ser interna a la aplicación.", nameof(ruta));
        }

        return result;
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