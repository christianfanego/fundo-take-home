namespace Fundo.Infrastructure;

/// <summary>
/// Idempotently seeds the denial blacklist at startup with 777-88-9999
/// (REQ-ENG-04). Safe to run on every start: an existing entry is left alone.
/// </summary>
public sealed class BlacklistSeeder
{
    public const string BlacklistedSsn = "777-88-9999";

    private readonly FundoDbContext _db;

    public BlacklistSeeder(FundoDbContext db)
    {
        _db = db;
    }

    public void Seed()
    {
        if (_db.SsnBlacklistEntries.Any(e => e.Ssn == BlacklistedSsn))
        {
            return;
        }

        _db.SsnBlacklistEntries.Add(new SsnBlacklistEntry(Guid.NewGuid(), BlacklistedSsn));
        _db.SaveChanges();
    }
}
