using Fundo.Application;
using Fundo.Domain;

namespace Fundo.Tests.Unit.Fakes;

/// <summary>
/// IDispatchOutbox fake (design D7): records every dispatched message in
/// arrival order and can simulate a delivery failure — e.g. an external crash
/// after the message was sent but before ProcessedAt was persisted — by
/// recording the send and then throwing. Deterministic substitute for the
/// real ExternalServiceClient used by the outbox poller tests.
/// </summary>
public sealed class RecordingDispatch : IDispatchOutbox
{
    public RecordingDispatch(int failuresRemaining = 0)
    {
        FailuresRemaining = failuresRemaining;
    }

    /// <summary>Messages handed to Dispatch in arrival order.</summary>
    public List<OutboxMessage> Dispatched { get; } = [];

    /// <summary>Remaining simulated failures; each one records the send, then throws.</summary>
    public int FailuresRemaining { get; set; }

    public Task Dispatch(OutboxMessage message)
    {
        Dispatched.Add(message);

        if (FailuresRemaining > 0)
        {
            FailuresRemaining--;
            throw new HttpRequestException("simulated failed delivery (non-2xx or network error)");
        }

        return Task.CompletedTask;
    }
}