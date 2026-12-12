namespace ControlMediciones.Domain;

public sealed class Planta : Entity
{
    private Planta()
    {
    }

    public Planta(Guid escaleraId, int numero)
    {
        if (escaleraId == Guid.Empty)
        {
            throw new ArgumentException("La escalera es obligatoria.", nameof(escaleraId));
        }

        EscaleraId = escaleraId;
        Numero = numero;
    }

    public Guid EscaleraId { get; private set; }

    public int Numero { get; private set; }

    public Escalera? Escalera { get; private set; }

    public ICollection<Mano> Manos { get; private set; } = new List<Mano>();
}