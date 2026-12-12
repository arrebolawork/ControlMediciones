namespace ControlMediciones.Domain;

public sealed class Escalera : Entity
{
    private Escalera()
    {
    }

    public Escalera(Guid portalId, string nombre)
    {
        if (portalId == Guid.Empty)
        {
            throw new ArgumentException("El portal es obligatorio.", nameof(portalId));
        }

        PortalId = portalId;
        Nombre = Required(nombre);
    }

    public Guid PortalId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public Portal? Portal { get; private set; }

    public ICollection<Planta> Plantas { get; private set; } = new List<Planta>();

    private static string Required(string value)
    {
        var result = value?.Trim();
        if (string.IsNullOrWhiteSpace(result) || result.Length > 80)
        {
            throw new ArgumentException("El nombre debe tener entre 1 y 80 caracteres.", nameof(value));
        }

        return result;
    }
}