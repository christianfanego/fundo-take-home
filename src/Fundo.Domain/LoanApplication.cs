namespace Fundo.Domain;

/// <summary>
/// A submitted loan application tied to a customer.
/// </summary>
public sealed class LoanApplication
{
    public Guid Id { get; private set; }
    public decimal RequestedAmount { get; private set; }
    public Guid CustomerId { get; private set; }

    // Parameterless constructor for EF Core materialization.
    private LoanApplication()
    {
    }

    public LoanApplication(Guid id, Guid customerId, decimal requestedAmount)
    {
        Id = id;
        CustomerId = customerId;
        RequestedAmount = requestedAmount;
    }

    /// <summary>
    /// Updates the requested amount for a returning customer's resubmission
    /// (REQ-API-03) — one application row per customer.
    /// </summary>
    public void Update(decimal requestedAmount)
    {
        RequestedAmount = requestedAmount;
    }
}
