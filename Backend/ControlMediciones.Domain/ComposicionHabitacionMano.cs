namespace ControlMediciones.Domain;

public sealed class ComposicionHabitacionMano
{
    private ComposicionHabitacionMano()
    {
    }

    public ComposicionHabitacionMano(Guid manoId, Guid tipoHabitacionId, int cantidad)
    {
        if (manoId == Guid.Empty)
        {
            throw new ArgumentException("La mano es obligatoria.", nameof(manoId));
        }

        if (tipoHabitacionId == Guid.Empty)
        {
            throw new ArgumentException("El tipo de habitación es obligatorio.", nameof(tipoHabitacionId));
        }

        if (cantidad is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe estar entre 1 y 20.");
        }

        ManoId = manoId;
        TipoHabitacionId = tipoHabitacionId;
        Cantidad = cantidad;
    }

    public Guid ManoId { get; private set; }

    public Guid TipoHabitacionId { get; private set; }

    public int Cantidad { get; private set; }

    public Mano? Mano { get; private set; }

    public TipoHabitacion? TipoHabitacion { get; private set; }
}