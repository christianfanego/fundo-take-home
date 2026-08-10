namespace Fundo.Domain;

/// <summary>
/// A transactional outbox row written in the same SaveChanges as the
/// customer and application it describes.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public string EventType { get; private set; }
    public string Payload { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }

    // Parameterless constructor for EF Core materialization.
    private OutboxMessage()
    {
        EventType = string.Empty;
        Payload = string.Empty;
    }

    public OutboxMessage(Guid id, Guid eventId, string eventType, string payload)
    {
        Id = id;
        EventId = eventId;
        EventType = eventType;
        Payload = payload;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkProcessed(DateTimeOffset processedAt)
    {
        ProcessedAt = processedAt;
    }
}
