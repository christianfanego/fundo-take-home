using System.Text.Json;
using Fundo.Application;
using Fundo.Domain;
using Fundo.Infrastructure;
using Fundo.Tests.Unit.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Fundo.Tests.Unit;

/// <summary>
/// Outbox poller contract (REQ-OBX-02): one poll pass reads unprocessed rows,
/// dispatches each with up to 5 attempts and exponential backoff, sets
/// ProcessedAt ONLY after a successful dispatch, and leaves the row pending
/// after exhaustion (at-least-once, REQ-OBX-03). Backoff is zeroed in tests.
/// </summary>
public class OutboxPollerServiceTests
{
    private sealed class PollerHarness : IDisposable
    {
        public required RecordingDispatch Dispatch { get; init; }
        public required ServiceProvider Provider { get; init; }
        public required OutboxPollerService Poller { get; init; }
        public required string ConnectionString { get; init; }
        public required string DbPath { get; init; }

        public FundoDbContext OpenDb()
            => new(new DbContextOptionsBuilder<FundoDbContext>().UseSqlite(ConnectionString).Options);

        public void Dispose()
        {
            Provider.Dispose();
            if (File.Exists(DbPath))
            {
                File.Delete(DbPath);
            }
        }
    }

    private static async Task<PollerHarness> CreateAsync(int failuresRemaining, int maxAttempts = 5)
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"fundo-poller-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False";

        // Seed the outbox table outside the poller's scope factory, then build a
        // minimal provider: scoped real DbContext + one singleton fake dispatcher.
        await using (var seed = new FundoDbContext(
            new DbContextOptionsBuilder<FundoDbContext>().UseSqlite(connectionString).Options))
        {
            await seed.Database.EnsureCreatedAsync();
        }

        var services = new ServiceCollection();
        services.AddDbContext<FundoDbContext>(o => o.UseSqlite(connectionString));
        var dispatch = new RecordingDispatch(failuresRemaining);
        services.AddSingleton<IDispatchOutbox>(dispatch);
        var provider = services.BuildServiceProvider();

        var poller = new OutboxPollerService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new OutboxPollerOptions
            {
                Enabled = false,
                IntervalSeconds = 5,
                MaxAttempts = maxAttempts,
                BackoffSeconds = [0, 0, 0, 0, 0],
            }),
            NullLogger<OutboxPollerService>.Instance);

        return new PollerHarness
        {
            Dispatch = dispatch,
            Provider = provider,
            Poller = poller,
            ConnectionString = connectionString,
            DbPath = dbPath,
        };
    }

    private static OutboxMessage PendingRow(string eventType, DateTimeOffset? processedAt = null)
    {
        var payload = new OutboxEventPayload(
            Guid.NewGuid(),
            eventType,
            new OutboxCustomerPayload(Guid.NewGuid(), "Ada Lovelace", "111-22-3333", "CA", "1 Lovelace Lane", "Analytical Engines"),
            new OutboxApplicationPayload(Guid.NewGuid(), 10000m));
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var row = new OutboxMessage(Guid.NewGuid(), payload.EventId, eventType, json);
        if (processedAt is not null)
        {
            row.MarkProcessed(processedAt.Value);
        }
        return row;
    }

    [Fact]
    public async Task DispatchSuccess_SetsProcessedAt_AndRemovesRowFromPendingSet()
    {
        using var harness = await CreateAsync(failuresRemaining: 0);
        await using (var db = harness.OpenDb())
        {
            db.OutboxMessages.Add(PendingRow("created"));
            await db.SaveChangesAsync();
        }

        await harness.Poller.ProcessPendingAsync();

        await using (var db = harness.OpenDb())
        {
            var row = await db.OutboxMessages.SingleAsync();
            Assert.NotNull(row.ProcessedAt);
            Assert.Equal(0, await db.OutboxMessages.CountAsync(m => m.ProcessedAt == null));
        }
        var sent = Assert.Single(harness.Dispatch.Dispatched);
        Assert.Equal("created", sent.EventType);
    }

    [Fact]
    public async Task ThreeFailuresThenSuccess_ProcessesOnFourthAttempt()
    {
        using var harness = await CreateAsync(failuresRemaining: 3);
        await using (var db = harness.OpenDb())
        {
            db.OutboxMessages.Add(PendingRow("created"));
            await db.SaveChangesAsync();
        }

        await harness.Poller.ProcessPendingAsync();

        await using (var db = harness.OpenDb())
        {
            Assert.NotNull((await db.OutboxMessages.SingleAsync()).ProcessedAt);
        }
        Assert.Equal(4, harness.Dispatch.Dispatched.Count); // 3 simulated failures + 1 success
    }

    [Fact]
    public async Task FiveFailures_ExhaustsAttempts_AndLeavesRowUnprocessed()
    {
        using var harness = await CreateAsync(failuresRemaining: int.MaxValue);
        await using (var db = harness.OpenDb())
        {
            db.OutboxMessages.Add(PendingRow("created"));
            await db.SaveChangesAsync();
        }

        await harness.Poller.ProcessPendingAsync();

        await using (var db = harness.OpenDb())
        {
            Assert.Null((await db.OutboxMessages.SingleAsync()).ProcessedAt);
            Assert.Equal(1, await db.OutboxMessages.CountAsync(m => m.ProcessedAt == null));
        }
        Assert.Equal(5, harness.Dispatch.Dispatched.Count); // exactly MaxAttempts, never more
    }

    [Fact]
    public async Task AlreadyProcessedRow_IsSkipped_ButPendingRowIsDispatched()
    {
        using var harness = await CreateAsync(failuresRemaining: 0);
        await using (var db = harness.OpenDb())
        {
            db.OutboxMessages.Add(PendingRow("updated", processedAt: DateTimeOffset.UtcNow));
            db.OutboxMessages.Add(PendingRow("created"));
            await db.SaveChangesAsync();
        }

        await harness.Poller.ProcessPendingAsync();

        var sent = Assert.Single(harness.Dispatch.Dispatched);
        Assert.Equal("created", sent.EventType);
    }
}