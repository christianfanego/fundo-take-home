using Fundo.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Fundo.Tests.Integration;

/// <summary>
/// REQ-ENG-04: the blacklist must be seeded at startup with 777-88-9999.
/// </summary>
public class SsnBlacklistSeederTests
{
    private static string NewDbPath()
        => Path.Combine(Path.GetTempPath(), $"fundo-seeder-{Guid.NewGuid():N}.db");

    private static FundoDbContext NewDb(string dbPath)
    {
        var options = new DbContextOptionsBuilder<FundoDbContext>()
            .UseSqlite($"Data Source={dbPath};Pooling=False")
            .Options;
        return new FundoDbContext(options);
    }

    [Fact]
    public void Seed_OnFreshDatabase_ContainsBlacklistedSsn()
    {
        var dbPath = NewDbPath();
        try
        {
            using (var db = NewDb(dbPath))
            {
                db.Database.EnsureCreated();

                new BlacklistSeeder(db).Seed();

                var blacklist = new SsnBlacklist(db);
                Assert.True(blacklist.Contains("777-88-9999"));
                Assert.False(blacklist.Contains("111-22-3333"));
            }
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Fact]
    public void Seed_WhenCalledTwice_DoesNotDuplicateBlacklistedSsn()
    {
        var dbPath = NewDbPath();
        try
        {
            using (var db = NewDb(dbPath))
            {
                db.Database.EnsureCreated();
                var seeder = new BlacklistSeeder(db);

                seeder.Seed();
                seeder.Seed();

                Assert.Equal(1, db.SsnBlacklistEntries.Count(e => e.Ssn == "777-88-9999"));
            }
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }
}
