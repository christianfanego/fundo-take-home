using Fundo.Application;
using Fundo.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Fundo.Infrastructure;

/// <summary>
/// Background service (design D3, REQ-OBX-02/03): polls unprocessed outbox
/// rows and dispatches each over HTTP through IDispatchOutbox. ProcessedAt is
/// set ONLY when the dispatch succeeds (the client throws on non-2xx), so
/// failures retry with exponential backoff up to MaxAttempts and the row stays
/// unprocessed after exhaustion — at-least-once delivery; the external mock
/// absorbs duplicates by SSN (REQ-OBX-03).
/// </summary>
public sealed class OutboxPollerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxPollerService> _logger;
    private readonly OutboxPollerOptions _options;

    public OutboxPollerService(
        IServiceScopeFactory scopeFactory,
        IOptions<OutboxPollerOptions> options,
        ILogger<OutboxPollerService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogDebug("Outbox poller disabled; hosted loop not started.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessPendingAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(_options.IntervalSeconds), stoppingToken);
        }
    }

    /// <summary>
    /// Runs ONE poll pass: dispatch every unprocessed row (oldest first). Tests
    /// drive this method directly and never await the hosted loop (design D7).
    /// </summary>
    public async Task ProcessPendingAsync(CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FundoDbContext>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatchOutbox>();

        // SQLite/EF cannot order DateTimeOffset in queries; fetch unprocessed
        // rows then order in memory (volumes are small, ordering keeps the
        // created-before-updated delivery order deterministic).
        var pending = (await db.OutboxMessages
                .Where(m => m.ProcessedAt == null)
                .ToListAsync(ct))
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToList();

        foreach (var message in pending)
        {
            await TryDispatchAsync(message, dispatcher, db, ct);
        }
    }

    private async Task TryDispatchAsync(
        OutboxMessage message,
        IDispatchOutbox dispatcher,
        FundoDbContext db,
        CancellationToken ct)
    {
        for (var attempt = 1; attempt <= _options.MaxAttempts; attempt++)
        {
            try
            {
                await dispatcher.Dispatch(message);
                message.MarkProcessed(DateTimeOffset.UtcNow);
                await db.SaveChangesAsync(ct);
                _logger.LogInformation(
                    "Dispatched outbox {OutboxId} ({EventType}) on attempt {Attempt}",
                    message.Id, message.EventType, attempt);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    "Dispatch attempt {Attempt}/{MaxAttempts} for outbox {OutboxId} ({EventType}) failed: {Error}",
                    attempt, _options.MaxAttempts, message.Id, message.EventType, ex.Message);

                if (attempt == _options.MaxAttempts)
                {
                    _logger.LogError(
                        "Outbox {OutboxId} ({EventType}) exhausted {MaxAttempts} attempts; left unprocessed for a later poll cycle (REQ-OBX-02).",
                        message.Id, message.EventType, _options.MaxAttempts);
                    return;
                }

                await Task.Delay(TimeSpan.FromSeconds(BackoffFor(attempt)), ct);
            }
        }
    }

    private int BackoffFor(int attempt)
        => _options.BackoffSeconds.Length > 0
            ? _options.BackoffSeconds[Math.Min(attempt - 1, _options.BackoffSeconds.Length - 1)]
            : 0;
}