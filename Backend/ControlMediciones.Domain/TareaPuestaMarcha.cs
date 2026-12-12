namespace ControlMediciones.Domain;

public sealed class TareaPuestaMarcha : Entity
{
    private TareaPuestaMarcha()
    {
    }

    public TareaPuestaMarcha(Guid viviendaId, string clave, bool completada)
    {
        if (viviendaId == Guid.Empty)
        {
            throw new ArgumentException("La vivienda es obligatoria.", nameof(viviendaId));
        }

        ViviendaId = viviendaId;
        Clave = Required(clave);
        Completada = completada;
    }

    public Guid ViviendaId { get; private set; }

    public string Clave { get; private set; } = string.Empty;

    public bool Completada { get; private set; }

    public void ActualizarEstado(bool completada)
    {
        Completada = completada;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private static string Required(string value)
    {
        var result = value?.Trim();
        if (string.IsNullOrWhiteSpace(result) || result.Length > 80)
        {
            throw new ArgumentException("La clave debe tener entre 1 y 80 caracteres.", nameof(value));
        }

        return result;
    }
}