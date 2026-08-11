using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Fundo.Tests.Integration;

/// <summary>
/// Fault-injection proof for REQ-API-02 / REQ-OBX-01: when the database
/// commit fails after the endpoint has begun persisting, the unit of work
/// rolls back ENTIRELY — no half-saved customer, no orphan application,
/// no outbox event — and the endpoint surfaces an error (5xx).
///
/// Fault-injection seam: a SQLite BEFORE INSERT trigger on the Applications
/// table raises ABORT. EF Core orders the customer INSERT before the
/// application INSERT (the application owns the FK to the customer), so the
/// customer row IS written inside the implicit SaveChanges transaction and
/// then rolled back when the trigger aborts the application insert. This is
/// the strongest possible atomicity proof: the failure happens mid-transaction,
/// after the first INSERT succeeded, and nothing survives the rollback.
/// The trigger is created against this factory's own temp-file database after
/// host startup, so the app's EnsureCreated + blacklist seed at startup are
/// unaffected and no other test's database is touched.
/// </summary>
public class CommitFailureTests
{
    [Fact]
    public async Task Submit_CommitFails_Returns500AndRollsBackAllThreeRows()
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        // Inject the failure AFTER startup so EnsureCreated + the seed run
        // normally; the trigger only fires on the request's insert.
        await using (var setupDb = factory.OpenDb())
        {
            await setupDb.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER inject_commit_failure " +
                "BEFORE INSERT ON Applications " +
                "BEGIN SELECT RAISE(ABORT, 'injected commit failure'); END;");
        }

        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            new { fullName = "Ada Lovelace", ssn = "111-22-3333", amount = 10000m, state = "CA", address = "1 Lovelace Lane", companyName = "Analytical Engines" });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        await using var db = factory.OpenDb();
        Assert.Equal(0, await db.Customers.CountAsync());
        Assert.Equal(0, await db.Applications.CountAsync());
        Assert.Equal(0, await db.OutboxMessages.CountAsync());
    }
}
