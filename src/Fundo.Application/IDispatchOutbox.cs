using Fundo.Domain;

namespace Fundo.Application;

/// <summary>
/// Port for dispatching a single outbox message to the external mock service.
/// Implemented by infrastructure; consumed by the outbox poller (slice 1c).
/// </summary>
public interface IDispatchOutbox
{
    Task Dispatch(OutboxMessage message);
}
