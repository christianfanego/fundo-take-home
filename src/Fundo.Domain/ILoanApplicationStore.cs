namespace Fundo.Domain;

/// <summary>
/// Port for persisting an approved loan application as a single unit of work:
/// customer (upsert by SSN) + application (insert or update) + outbox message
/// commit in ONE transaction (REQ-API-02/03).
/// </summary>
public interface ILoanApplicationStore
{
    SubmitResult Submit(LoanApplicationRequest request);
}
