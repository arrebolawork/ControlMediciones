using System.Globalization;

namespace ControlMediciones.Domain;

public sealed class Medicion : Entity
{
    private Medicion()
    {
    }

    public Medicion(Guid inspeccionId, Guid? habitacionId, Guid puntoMedicionId, string codigoPuntoAplicado,
        string nombrePuntoAplicado, TipoPuntoMedicion tipoPuntoAplicado, string versionNormativaAplicada,
        decimal minimoAplicado, string unidadAplicada, bool obligatoria)
    {
        if (inspeccionId == Guid.Empty || habitacionId == Guid.Empty || puntoMedicionId == Guid.Empty)
        {
            throw new ArgumentException("La inspección, habitación y punto de medición son obligatorios.");
        }

        if (!Enum.IsDefined(tipoPuntoAplicado))
        {
            throw new ArgumentOutOfRangeException(nameof(tipoPuntoAplicado));
        }

        InspeccionId = inspeccionId;
        HabitacionId = habitacionId;
        PuntoMedicionId = puntoMedicionId;
        CodigoPuntoAplicado = Required(codigoPuntoAplicado, nameof(codigoPuntoAplicado), 40);
        NombrePuntoAplicado = Required(nombrePuntoAplicado, nameof(nombrePuntoAplicado), 120);
        TipoPuntoAplicado = tipoPuntoAplicado;
        VersionNormativaAplicada = Required(versionNormativaAplicada, nameof(versionNormativaAplicada), 40);
        if (minimoAplicado < 0 || minimoAplicado > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(minimoAplicado));
        }

        MinimoAplicado = minimoAplicado;
        UnidadAplicada = Required(unidadAplicada, nameof(unidadAplicada), 24);
        Obligatoria = obligatoria;
    }

    public Guid InspeccionId { get; private set; }

    public Guid? HabitacionId { get; private set; }

    public Guid PuntoMedicionId { get; private set; }

    public string CodigoPuntoAplicado { get; private set; } = string.Empty;

    public string NombrePuntoAplicado { get; private set; } = string.Empty;

    public TipoPuntoMedicion TipoPuntoAplicado { get; private set; }

    public string VersionNormativaAplicada { get; private set; } = string.Empty;

    public decimal MinimoAplicado { get; private set; }

    public string UnidadAplicada { get; private set; } = string.Empty;

    public bool Obligatoria { get; private set; }

    public decimal? Valor { get; private set; }

    public string? Observaciones { get; private set; }

    public string? ModificadaPor { get; private set; }

    public DateTimeOffset? ModificadaEnUtc { get; private set; }

    public Inspeccion? Inspeccion { get; private set; }

    public Habitacion? Habitacion { get; private set; }

    public PuntoMedicion? PuntoMedicion { get; private set; }

    public ResultadoMedicion Resultado => !Valor.HasValue
        ? Obligatoria ? ResultadoMedicion.Incompleta : ResultadoMedicion.Pendiente
        : Valor.Value >= MinimoAplicado ? ResultadoMedicion.Favorable : ResultadoMedicion.Desfavorable;

    public AuditEntry ActualizarValor(decimal? valor, string actorId, string? observaciones, DateTimeOffset actualizadoEnUtc)
    {
        if (valor is < 0 or > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(valor));
        }

        var actor = Required(actorId, nameof(actorId), 256);
        var observacionesNormalizadas = Optional(observaciones, 2000);
        if (actualizadoEnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(actualizadoEnUtc));
        }

        var anterior = Valor?.ToString(CultureInfo.InvariantCulture);
        var nuevo = valor?.ToString(CultureInfo.InvariantCulture);
        Valor = valor;
        Observaciones = observacionesNormalizadas;
        ModificadaPor = actor;
        ModificadaEnUtc = actualizadoEnUtc;
        MarkUpdated(actualizadoEnUtc);

        return new AuditEntry(nameof(Medicion), Id, actor, "Actualizar", "Valor", anterior, nuevo,
            actualizadoEnUtc);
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