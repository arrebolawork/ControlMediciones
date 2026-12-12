namespace ControlMediciones.Application.Works;

public sealed record DefinicionTareaPuestaMarcha(string Clave, string Titulo);

public sealed record TareaPuestaMarchaDto(string Clave, string Titulo, bool Completada);

public static class CatalogoPuestaMarcha
{
    private static readonly IReadOnlyList<DefinicionTareaPuestaMarcha> definiciones =
        Array.AsReadOnly<DefinicionTareaPuestaMarcha>(
    [
        new("revisar-equipo-conductos", "Revisar el equipo de ventilación, las conexiones y los conductos visibles."),
        new("comprobar-filtros", "Comprobar la limpieza, el estado y la correcta colocación de los filtros."),
        new("verificar-entradas-aire", "Verificar que las entradas de aire estén libres y correctamente instaladas."),
        new("verificar-salidas-aire", "Verificar que las salidas y bocas de extracción estén libres y correctamente instaladas."),
        new("comprobar-mandos", "Comprobar los mandos y los modos de funcionamiento disponibles."),
        new("comprobar-funcionamiento", "Poner en marcha el sistema y revisar su funcionamiento, vibraciones y ruidos."),
        new("medir-caudales", "Comprobar y registrar los caudales de aire previstos para la puesta en marcha."),
        new("entrega-usuario", "Explicar el uso y mantenimiento básico del sistema y realizar la entrega al usuario.")
        ]);

    public static IReadOnlyList<DefinicionTareaPuestaMarcha> Tareas => definiciones;

    public static bool Contiene(string clave) => definiciones.Any(tarea => tarea.Clave == clave);
}

public interface IPuestaMarchaRepository
{
    Task<IReadOnlyDictionary<string, bool>?> GetEstadosAsync(Guid viviendaId, CancellationToken cancellationToken);

    Task<bool> ActualizarEstadoAsync(Guid viviendaId, string clave, bool completada,
        CancellationToken cancellationToken);
}