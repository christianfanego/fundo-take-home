using Fundo.Domain;

namespace Fundo.Infrastructure;

/// <summary>
/// ILoanApplicationStore backed by the DbContext unit of work. Upserts the
/// customer by unique SSN, inserts or updates the application, enqueues the
/// matching outbox message, and commits everything in ONE SaveChanges
/// (REQ-API-02/03, REQ-OBX-01).
/// </summary>
public sealed class LoanApplicationStore : ILoanApplicationStore
{
    public const string EventTypeCreated = "created";
    public const string EventTypeUpdated = "updated";

    private readonly FundoDbContext _db;
    private readonly IOutboxWriter _outbox;

    public LoanApplicationStore(FundoDbContext db, IOutboxWriter outbox)
    {
        _db = db;
        _outbox = outbox;
    }

    public SubmitResult Submit(LoanApplicationRequest request)
    {
        var customer = _db.Customers.SingleOrDefault(c => c.Ssn == request.Ssn);

        if (customer is null)
        {
            return SubmitNew(request);
        }

        return SubmitUpdate(request, customer);
    }

    private SubmitResult SubmitNew(LoanApplicationRequest request)
    {
        var customer = new Customer(Guid.NewGuid(), request.FullName, request.Ssn, request.State, request.Address, request.CompanyName);
        var application = new LoanApplication(Guid.NewGuid(), customer.Id, request.Amount);

        _db.Customers.Add(customer);
        _db.Applications.Add(application);
        EnqueueEvent(EventTypeCreated, customer, application);

        _db.SaveChanges();
        return new SubmitResult(created: true, application.Id);
    }

    private SubmitResult SubmitUpdate(LoanApplicationRequest request, Customer customer)
    {
        customer.Update(request.FullName, request.State, request.Address, request.CompanyName);
        var application = _db.Applications.Single(a => a.CustomerId == customer.Id);
        application.Update(request.Amount);
        EnqueueEvent(EventTypeUpdated, customer, application);

        _db.SaveChanges();
        return new SubmitResult(created: false, application.Id);
    }

    private void EnqueueEvent(string eventType, Customer customer, LoanApplication application)
    {
        var eventId = Guid.NewGuid();
        _outbox.Enqueue(
            eventId,
            eventType,
            new OutboxEventPayload(
                eventId,
                eventType,
                new OutboxCustomerPayload(
                    customer.Id,
                    customer.FullName,
                    customer.Ssn,
                    customer.State,
                    customer.Address,
                    customer.CompanyName),
                new OutboxApplicationPayload(application.Id, application.RequestedAmount)));
    }
}
