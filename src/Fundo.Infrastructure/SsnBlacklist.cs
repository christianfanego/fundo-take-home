using Fundo.Domain;

namespace Fundo.Infrastructure;

/// <summary>
/// ISsnBlacklist backed by the seeded blacklist table (REQ-ENG-04).
/// </summary>
public sealed class SsnBlacklist : ISsnBlacklist
{
    private readonly FundoDbContext _db;

    public SsnBlacklist(FundoDbContext db)
    {
        _db = db;
    }

    public bool Contains(string ssn) => _db.SsnBlacklistEntries.Any(e => e.Ssn == ssn);
}
