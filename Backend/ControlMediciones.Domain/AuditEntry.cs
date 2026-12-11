namespace ControlMediciones.Domain;

public sealed class AuditEntry : Entity
{
    private AuditEntry()
    {
    }

    public AuditEntry(string entityType, Guid entityId, string actorId, string action, string field,
        string? oldValue, string? newValue, DateTimeOffset occurredAtUtc)
    {
        if (entityId == Guid.Empty)
        {
            throw new ArgumentException("La entidad auditada es obligatoria.", nameof(entityId));
        }

        if (occurredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("La fecha debe estar expresada en UTC.", nameof(occurredAtUtc));
        }

        EntityType = Required(entityType, nameof(entityType), 80);
        EntityId = entityId;
        ActorId = Required(actorId, nameof(actorId), 256);
        Action = Required(action, nameof(action), 40);
        Field = Required(field, nameof(field), 80);
        OldValue = Optional(oldValue, 4000);
        NewValue = Optional(newValue, 4000);
        OccurredAtUtc = occurredAtUtc;
    }

    public string EntityType { get; private set; } = string.Empty;

    public Guid EntityId { get; private set; }

    public string ActorId { get; private set; } = string.Empty;

    public string Action { get; private set; } = string.Empty;

    public string Field { get; private set; } = string.Empty;

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    private static string Required(string value, string parameter, int maxLength)
    {
        var result = value?.Trim();
        if (string.IsNullOrWhiteSpace(result) || result.Length > maxLength)
        {
            throw new ArgumentException($"El valor debe tener entre 1 y {maxLength} caracteres.", parameter);
        }

        return result;
    }

    private static string? Optional(string? value, int maxLength)
    {
        var result = value?.Trim();
        if (result?.Length > maxLength)
        {
            throw new ArgumentException($"El valor no puede superar {maxLength} caracteres.", nameof(value));
        }

        return string.IsNullOrEmpty(result) ? null : result;
    }
}