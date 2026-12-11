namespace ControlMediciones.Domain;

public sealed class ReglaNormativa : Entity
{
    private ReglaNormativa()
    {
    }

    public ReglaNormativa(Guid versionNormativaId, Guid puntoMedicionId, decimal minimo, string unidad,
        bool obligatoria)
    {
        if (versionNormativaId == Guid.Empty)
        {
            throw new ArgumentException("La versión normativa es obligatoria.", nameof(versionNormativaId));
        }

        if (puntoMedicionId == Guid.Empty)
        {
            throw new ArgumentException("El punto de medición es obligatorio.", nameof(puntoMedicionId));
        }

        VersionNormativaId = versionNormativaId;
        PuntoMedicionId = puntoMedicionId;
        EstablecerValores(minimo, unidad, obligatoria);
    }

    public Guid VersionNormativaId { get; private set; }

    public Guid PuntoMedicionId { get; private set; }

    public decimal Minimo { get; private set; }

    public string Unidad { get; private set; } = string.Empty;

    public bool Obligatoria { get; private set; }

    public VersionNormativa? VersionNormativa { get; private set; }

    public PuntoMedicion? PuntoMedicion { get; private set; }

    public void Actualizar(decimal minimo, string unidad, bool obligatoria)
    {
        EstablecerValores(minimo, unidad, obligatoria);
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private void EstablecerValores(decimal minimo, string unidad, bool obligatoria)
    {
        if (minimo < 0 || minimo > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(minimo), "El mínimo debe estar entre 0 y 1000000.");
        }

        var unidadNormalizada = unidad?.Trim();
        if (string.IsNullOrWhiteSpace(unidadNormalizada) || unidadNormalizada.Length > 24)
        {
            throw new ArgumentException("La unidad debe tener entre 1 y 24 caracteres.", nameof(unidad));
        }

        Minimo = minimo;
        Unidad = unidadNormalizada;
        Obligatoria = obligatoria;
    }
}