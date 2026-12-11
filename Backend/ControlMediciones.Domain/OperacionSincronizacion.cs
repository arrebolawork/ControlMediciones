namespace ControlMediciones.Domain;

public sealed class OperacionSincronizacion : Entity
{
    private OperacionSincronizacion()
    {
    }

    public OperacionSincronizacion(Guid operationId, string userId, Guid inspectionId, int resultingRevision,
        DateTimeOffset appliedAtUtc)
    {
        if (operationId == Guid.Empty || inspectionId == Guid.Empty)
        {
            throw new ArgumentException("La operación y la inspección son obligatorias.");
        }

        if (resultingRevision < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(resultingRevision));
        }

        if (appliedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(appliedAtUtc));
        }

        OperationId = operationId;
        UserId = Required(userId, nameof(userId), 256);
        InspectionId = inspectionId;
        ResultingRevision = resultingRevision;
        AppliedAtUtc = appliedAtUtc;
    }

    public Guid OperationId { get; private set; }

    public string UserId { get; private set; } = string.Empty;

    public Guid InspectionId { get; private set; }

    public int ResultingRevision { get; private set; }

    public DateTimeOffset AppliedAtUtc { get; private set; }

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