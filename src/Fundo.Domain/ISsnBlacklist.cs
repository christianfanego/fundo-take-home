namespace Fundo.Domain;

/// <summary>
/// Port for checking whether an SSN is on the denial blacklist. The domain
/// depends only on this interface — never on EF or a database.
/// </summary>
public interface ISsnBlacklist
{
    bool Contains(string ssn);
}
