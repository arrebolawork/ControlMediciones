using ControlMediciones.Domain;

namespace ControlMediciones.IntegrationTests;

internal static class ResidentialTestHierarchy
{
    public static (Portal Portal, Escalera Escalera, Planta Planta, Mano Mano) Create(
        Guid obraId, string portalName, string manoName, int numeroPlanta, int numeroHabitaciones = 1)
    {
        var portal = new Portal(obraId, portalName);
        var escalera = new Escalera(portal.Id, "Escalera 1");
        var planta = new Planta(escalera.Id, numeroPlanta);
        var mano = new Mano(planta.Id, manoName, numeroHabitaciones);
        return (portal, escalera, planta, mano);
    }
}