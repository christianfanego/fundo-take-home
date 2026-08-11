namespace Fundo.Infrastructure;

/// <summary>
/// Serialized outbox payload contract (REQ-MOCK-03): event identity plus the
/// customer and application sections the external mock stores.
/// </summary>
public sealed record OutboxEventPayload(
    Guid EventId,
    string EventType,
    OutboxCustomerPayload Customer,
    OutboxApplicationPayload Application);

public sealed record OutboxCustomerPayload(
    Guid Id,
    string FullName,
    string Ssn,
    string State,
    string Address,
    string CompanyName);

public sealed record OutboxApplicationPayload(Guid Id, decimal Amount);
