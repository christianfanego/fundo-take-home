namespace Fundo.Domain;

/// <summary>
/// A loan applicant, uniquely identified by SSN.
/// </summary>
public sealed class Customer
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; }
    public string Ssn { get; private set; }
    public string State { get; private set; }

    // Parameterless constructor for EF Core materialization.
    private Customer()
    {
        FullName = string.Empty;
        Ssn = string.Empty;
        State = string.Empty;
    }

    public Customer(Guid id, string fullName, string ssn, string state)
    {
        Id = id;
        FullName = fullName;
        Ssn = ssn;
        State = state;
    }

    /// <summary>
    /// Updates mutable profile fields for a returning customer (REQ-API-03).
    /// </summary>
    public void Update(string fullName, string state)
    {
        FullName = fullName;
        State = state;
    }
}
