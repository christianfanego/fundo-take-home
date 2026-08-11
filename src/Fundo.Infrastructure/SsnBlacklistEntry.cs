namespace Fundo.Infrastructure;

/// <summary>
/// Infrastructure-only entity for the denial blacklist table. The domain sees
/// only the ISsnBlacklist port, never this row (REQ-ENG-03/04).
/// </summary>
public sealed class SsnBlacklistEntry
{
    public Guid Id { get; private set; }
    public string Ssn { get; private set; }

    private SsnBlacklistEntry()
    {
        Ssn = string.Empty;
    }

    public SsnBlacklistEntry(Guid id, string ssn)
    {
        Id = id;
        Ssn = ssn;
    }
}
