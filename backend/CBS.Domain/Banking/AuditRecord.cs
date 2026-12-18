namespace CBS.Domain.Banking;

public sealed class AuditRecord
{
    private AuditRecord()
    {
    }

    public Guid Id { get; private set; }
    public string ActorId { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string TargetType { get; private set; } = string.Empty;
    public Guid TargetId { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }

    public static AuditRecord Create(
        string actorId,
        string action,
        string targetType,
        Guid targetId,
        string correlationId,
        DateTimeOffset occurredAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            ActorId = actorId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            CorrelationId = correlationId,
            OccurredAt = occurredAt
        };
}
