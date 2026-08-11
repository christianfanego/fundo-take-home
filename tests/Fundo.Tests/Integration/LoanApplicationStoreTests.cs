using Fundo.Domain;
using Fundo.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Fundo.Tests.Integration;

/// <summary>
/// REQ-API-02/03, REQ-OBX-01: the store persists customer + application +
/// outbox in one SaveChanges and upserts by SSN on resubmission.
/// </summary>
public class LoanApplicationStoreTests
{
    private static LoanApplicationRequest NewRequest(string ssn, decimal amount = 10000m, string state = "CA")
    {
        var ok = LoanApplicationRequest.TryCreate("Ada Lovelace", ssn, amount, state, out var request, out _);
        Assert.True(ok);
        return request!;
    }

    private static (string DbPath, FundoDbContext Db) CreateDb()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"fundo-store-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<FundoDbContext>()
            .UseSqlite($"Data Source={dbPath};Pooling=False")
            .Options;
        var db = new FundoDbContext(options);
        db.Database.EnsureCreated();
        return (dbPath, db);
    }

    [Fact]
    public void Submit_NewCustomer_InsertsCustomerApplicationAndCreatedOutbox()
    {
        var (dbPath, db) = CreateDb();
        try
        {
            var store = new LoanApplicationStore(db, new OutboxWriter(db));

            var result = store.Submit(NewRequest("111-22-3333"));

            Assert.True(result.Created);
            Assert.Equal(1, db.Customers.Count());
            Assert.Equal(1, db.Applications.Count());
            var outbox = db.OutboxMessages.Single();
            Assert.Equal("created", outbox.EventType);
            Assert.Null(outbox.ProcessedAt);
        }
        finally
        {
            db.Dispose();
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Fact]
    public void Submit_SameSsnTwice_UpdatesSingleCustomerAndApplication()
    {
        var (dbPath, db) = CreateDb();
        try
        {
            var store = new LoanApplicationStore(db, new OutboxWriter(db));

            var first = store.Submit(NewRequest("111-22-3333", amount: 10000m));
            var second = store.Submit(NewRequest("111-22-3333", amount: 20000m));

            Assert.True(first.Created);
            Assert.False(second.Created);
            Assert.Equal(first.ApplicationId, second.ApplicationId);
            Assert.Equal(1, db.Customers.Count());
            Assert.Equal(1, db.Applications.Count());
            Assert.Equal(20000m, db.Applications.Single().RequestedAmount);
            Assert.Equal(
                new[] { "created", "updated" },
                db.OutboxMessages.Select(o => o.EventType).OrderBy(e => e).ToArray());
        }
        finally
        {
            db.Dispose();
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }
}
