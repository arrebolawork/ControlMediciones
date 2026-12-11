namespace ControlMediciones.Domain;

public enum TipoPuntoMedicion
{
    Admision,
    Extraccion
}

public enum EstadoInspeccion
{
    Incompleta,
    Favorable,
    Desfavorable
}

public enum ResultadoMedicion
{
    Pendiente,
    Favorable,
    Desfavorable,
    Incompleta
}

public enum EstadoVersionNormativa
{
    Borrador,
    Vigente,
    Archivada
}