namespace ControlMediciones.Application.Security;

public static class RoleNames
{
    public const string Administrator = "Administrador";
    public const string Supervisor = "Supervisor";
    public const string Technician = "Técnico";
    public const string ReadOnly = "Consulta";

    public static IReadOnlyCollection<string> All { get; } =
    [
        Administrator,
        Supervisor,
        Technician,
        ReadOnly
    ];
}