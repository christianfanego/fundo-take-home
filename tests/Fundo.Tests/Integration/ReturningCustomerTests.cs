using System.Net;
using System.Net.Http.Json;
using Fundo.Api;
using Fundo.Infrastructure;
using Fundo.Tests.Unit.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fundo.Tests.Integration;

/// <summary>
/// Returning-customer integration test (REQ-API-03, REQ-OBX-02/03): a second
/// submission with the same SSN reuses the customer row, updates the
/// application, and emits an updated outbox event. Dispatch is driven
/// DETERMINISTICALLY — the background poller is disabled in the test factory
/// (design D7) and the RecordingDispatch fake is invoked through the poller's
/// single pass; tests never await the real poller.
/// </summary>
public class ReturningCustomerTests
{
    private sealed record SubmitResponse(Guid ApplicationId, decimal Amount, string Status);

    private readonly SubmitLoanApplicationRequest _first = new("Ada Lovelace", "111-22-3333", 10000m, "CA", "1 Lovelace Lane", "Analytical Engines");
    private readonly SubmitLoanApplicationRequest _second = new("Ada Lovelace", "111-22-3333", 20000m, "CA", "2 Analytical Plaza", "Analytical Engines Ltd");

    private static OutboxPollerService ResolvePoller(FundoFactory factory)
        => factory.Services.GetServices<IHostedService>().OfType<OutboxPollerService>().Single();

    [Fact]
    public async Task ReturningCustomer_SecondSubmitUpdatesRows_EmitsCreatedThenUpdated_AndDispatchesBothInOrder()
    {
        var dispatch = new RecordingDispatch();
        using var factory = new FundoFactory { Dispatcher = dispatch };
        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/loan-applications", _first);
        var second = await client.PostAsJsonAsync("/api/loan-applications", _second);
        var secondBody = await second.Content.ReadFromJsonAsync<SubmitResponse>();

        // REQ-API-03: 201 on create, 200 on update, response carries updated amount.
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.NotNull(secondBody);
        Assert.Equal(20000m, secondBody!.Amount);
        Assert.Equal("Approved", secondBody.Status);

        // One customer row (unique SSN), one updated application row, outbox
        // [created, updated]; nothing dispatched yet (poller disabled).
        await using (var db = factory.OpenDb())
        {
            Assert.Equal(1, await db.Customers.CountAsync());
            Assert.Equal(1, await db.Applications.CountAsync());
            Assert.Equal(20000m, (await db.Applications.SingleAsync()).RequestedAmount);
            // The second submission's profile fields (address, company name)
            // flow through Customer.Update into the stored row.
            var customer = await db.Customers.SingleAsync();
            Assert.Equal("2 Analytical Plaza", customer.Address);
            Assert.Equal("Analytical Engines Ltd", customer.CompanyName);
            Assert.Equal(
                new[] { "created", "updated" },
                await db.OutboxMessages.Select(o => o.EventType).OrderBy(e => e).ToListAsync());
            Assert.All(await db.OutboxMessages.ToListAsync(), m => Assert.Null(m.ProcessedAt));
        }

        // Deterministic dispatch: one poller pass delivers both rows in order.
        await ResolvePoller(factory).ProcessPendingAsync();

        Assert.Equal(
            new[] { "created", "updated" },
            dispatch.Dispatched.Select(m => m.EventType).ToArray());

        // ProcessedAt set only after successful (2xx) dispatch — RecordingDispatch
        // completed, so both rows are processed; DB state still 1/1/2.
        await using (var db = factory.OpenDb())
        {
            Assert.All(await db.OutboxMessages.ToListAsync(), m => Assert.NotNull(m.ProcessedAt));
            Assert.Equal(1, await db.Customers.CountAsync());
            Assert.Equal(1, await db.Applications.CountAsync());
        }
    }

    [Fact]
    public async Task DeliveryFailureAfterSend_RedeliversSameEvent_WithoutDuplicateRecord()
    {
        // Simulate "crash after send, before ProcessedAt": the fake records the
        // send but throws — the poller retries up to 5 attempts (REQ-OBX-02)
        // and leaves the row unprocessed after exhaustion.
        var dispatch = new RecordingDispatch(failuresRemaining: 5);
        using var factory = new FundoFactory { Dispatcher = dispatch };
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/loan-applications", _first);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var poller = ResolvePoller(factory);

        // Cycle 1: sent 5 times, every attempt fails → still pending.
        await poller.ProcessPendingAsync();
        await using (var db = factory.OpenDb())
        {
            Assert.Equal(5, dispatch.Dispatched.Count);
            Assert.Null((await db.OutboxMessages.SingleAsync()).ProcessedAt);
        }

        // Cycle 2 (at-least-once redelivery, REQ-OBX-03): the same event is
        // re-sent and now succeeds; the mock upserts by SSN, so the local DB
        // converges to exactly one customer / application / event row.
        await poller.ProcessPendingAsync();
        await using (var db = factory.OpenDb())
        {
            Assert.Equal(6, dispatch.Dispatched.Count);
            Assert.Equal(1, await db.Customers.CountAsync());
            Assert.Equal(1, await db.Applications.CountAsync());
            Assert.Equal(1, await db.OutboxMessages.CountAsync());
            Assert.NotNull((await db.OutboxMessages.SingleAsync()).ProcessedAt);
        }
    }
}