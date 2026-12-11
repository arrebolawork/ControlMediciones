namespace ControlMediciones.Domain;

public sealed class VersionNormativa : Entity
{
    private VersionNormativa()
    {
    }

    public VersionNormativa(string codigo, string nombre, DateOnly vigenteDesde, DateOnly? vigenteHasta = null)
    {
        EstablecerDatos(codigo, nombre, vigenteDesde, vigenteHasta);
        Estado = EstadoVersionNormativa.Borrador;
    }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public DateOnly VigenteDesde { get; private set; }

    public DateOnly? VigenteHasta { get; private set; }

    public EstadoVersionNormativa Estado { get; private set; }

    public ICollection<ReglaNormativa> Reglas { get; private set; } = new List<ReglaNormativa>();

    public bool EsAplicableEn(DateOnly fecha) =>
        Estado == EstadoVersionNormativa.Vigente
        && fecha >= VigenteDesde
        && (!VigenteHasta.HasValue || fecha <= VigenteHasta.Value);

    public void AgregarRegla(ReglaNormativa regla)
    {
        ArgumentNullException.ThrowIfNull(regla);
        if (Estado != EstadoVersionNormativa.Borrador)
        {
            throw new InvalidOperationException("Solo se pueden añadir reglas a una versión en borrador.");
        }

        if (regla.VersionNormativaId != Id)
        {
            throw new ArgumentException("La regla pertenece a otra versión normativa.", nameof(regla));
        }

        if (Reglas.Any(existing => existing.PuntoMedicionId == regla.PuntoMedicionId))
        {
            throw new InvalidOperationException("La versión ya contiene una regla para ese punto de medición.");
        }

        Reglas.Add(regla);
    }

    public void Actualizar(string codigo, string nombre, DateOnly vigenteDesde, DateOnly? vigenteHasta)
    {
        if (Estado == EstadoVersionNormativa.Archivada)
        {
            throw new InvalidOperationException("Una versión archivada no se puede modificar.");
        }

        EstablecerDatos(codigo, nombre, vigenteDesde, vigenteHasta);
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    public void Activar()
    {
        if (Reglas.Count == 0)
        {
            throw new InvalidOperationException("No se puede activar una versión sin reglas normativas.");
        }

        Estado = EstadoVersionNormativa.Vigente;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    public void Archivar()
    {
        Estado = EstadoVersionNormativa.Archivada;
        MarkUpdated(DateTimeOffset.UtcNow);
    }

    private void EstablecerDatos(string codigo, string nombre, DateOnly vigenteDesde, DateOnly? vigenteHasta)
    {
        var codigoNormalizado = Required(codigo, nameof(codigo), 40).ToUpperInvariant();
        var nombreNormalizado = Required(nombre, nameof(nombre), 160);
        if (vigenteHasta.HasValue && vigenteHasta.Value < vigenteDesde)
        {
            throw new ArgumentException("La fecha final de vigencia no puede ser anterior a la fecha inicial.", nameof(vigenteHasta));
        }

        Codigo = codigoNormalizado;
        Nombre = nombreNormalizado;
        VigenteDesde = vigenteDesde;
        VigenteHasta = vigenteHasta;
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