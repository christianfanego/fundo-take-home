namespace Fundo.Infrastructure;

/// <summary>
/// Configuration for the outbox poller (design D3, REQ-OBX-02). Defaults match
/// production intent: poll every 5 seconds, up to 5 attempts per row with
/// exponential backoff 1→16s. Tests disable the hosted loop and zero the
/// backoff (design D7 determinism).
/// </summary>
public sealed class OutboxPollerOptions
{
    /// <summary>When false the hosted background loop returns immediately; the
    /// single-pass method can still be driven deterministically (tests).</summary>
    public bool Enabled { get; set; } = true;

    public int IntervalSeconds { get; set; } = 5;

    public int MaxAttempts { get; set; } = 5;

    /// <summary>Seconds to wait before retry attempt N+1 (index 0 = before attempt 2).</summary>
    public int[] BackoffSeconds { get; set; } = [1, 2, 4, 8, 16];
}