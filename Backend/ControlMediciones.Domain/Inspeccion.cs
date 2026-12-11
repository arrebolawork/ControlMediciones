namespace ControlMediciones.Domain;

public sealed class Inspeccion : Entity
{
    private Inspeccion()
    {
    }

    public Inspeccion(Guid id, Guid viviendaId, string tecnicoId, DateOnly fecha, Guid versionNormativaId,
        string versionNormativaCodigo, DateTimeOffset creadaEnUtc) : base(id)
    {
        if (viviendaId == Guid.Empty || versionNormativaId == Guid.Empty)
        {
            throw new ArgumentException("La vivienda y la versión normativa son obligatorias.");
        }

        if (creadaEnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(creadaEnUtc));
        }

        ViviendaId = viviendaId;
        TecnicoId = Required(tecnicoId, nameof(tecnicoId), 256);
        Fecha = fecha;
        VersionNormativaId = versionNormativaId;
        VersionNormativaCodigo = Required(versionNormativaCodigo, nameof(versionNormativaCodigo), 40);
        CreadaEnUtc = creadaEnUtc;
        Estado = EstadoInspeccion.Incompleta;
    }

    public Guid ViviendaId { get; private set; }

    public string TecnicoId { get; private set; } = string.Empty;

    public DateOnly Fecha { get; private set; }

    public Guid VersionNormativaId { get; private set; }

    public string VersionNormativaCodigo { get; private set; } = string.Empty;

    public DateTimeOffset CreadaEnUtc { get; private set; }

    public EstadoInspeccion Estado { get; private set; }

    public int Revision { get; private set; }

    public Vivienda? Vivienda { get; private set; }

    public VersionNormativa? VersionNormativa { get; private set; }

    public ICollection<Medicion> Mediciones { get; private set; } = new List<Medicion>();

    public void AgregarMedicion(Medicion medicion)
    {
        ArgumentNullException.ThrowIfNull(medicion);
        if (medicion.InspeccionId != Id)
        {
            throw new ArgumentException("La medición pertenece a otra inspección.", nameof(medicion));
        }

        if (Mediciones.Any(existing => existing.HabitacionId == medicion.HabitacionId
            && existing.PuntoMedicionId == medicion.PuntoMedicionId))
        {
            throw new InvalidOperationException("Ya existe una medición para ese punto y habitación.");
        }

        Mediciones.Add(medicion);
        RecalcularEstado(DateTimeOffset.UtcNow);
    }

    public EstadoInspeccion RecalcularEstado(DateTimeOffset actualizadoEnUtc)
    {
        if (actualizadoEnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(actualizadoEnUtc));
        }

        if (Mediciones.Count == 0
            || Mediciones.Any(medicion => medicion.Obligatoria && !medicion.Valor.HasValue)
            || Mediciones.All(medicion => !medicion.Valor.HasValue))
        {
            Estado = EstadoInspeccion.Incompleta;
        }
        else if (Mediciones.Any(medicion => medicion.Valor.HasValue
            && medicion.Valor.Value < medicion.MinimoAplicado))
        {
            Estado = EstadoInspeccion.Desfavorable;
        }
        else
        {
            Estado = EstadoInspeccion.Favorable;
        }

        MarkUpdated(actualizadoEnUtc);
        return Estado;
    }

    public int IncrementarRevision(DateTimeOffset actualizadoEnUtc)
    {
        if (actualizadoEnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(actualizadoEnUtc));
        }

        if (Revision == int.MaxValue)
        {
            throw new InvalidOperationException("Se alcanzó el límite de revisiones de la inspección.");
        }

        Revision++;
        MarkUpdated(actualizadoEnUtc);
        return Revision;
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