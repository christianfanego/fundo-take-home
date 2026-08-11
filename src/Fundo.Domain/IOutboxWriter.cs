namespace Fundo.Domain;

/// <summary>
/// Port for enqueueing an outbox message. The row is added to the unit of work
/// and committed in the SAME SaveChanges as the customer and application it
/// describes (REQ-OBX-01) — dispatch itself is out of scope for this port.
/// </summary>
public interface IOutboxWriter
{
    void Enqueue(Guid eventId, string eventType, object payload);
}
