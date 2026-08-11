using System.Text.Json;

namespace ExternalMock;

/// <summary>Inbound event payload (REQ-MOCK-03): { eventId, eventType, customer{...}, application{...} }.</summary>
public sealed record MockEventPayload(Guid EventId, string EventType, MockCustomer Customer, MockApplication Application);

public sealed record MockCustomer(Guid Id, string FullName, string Ssn, string State, string Address, string CompanyName);

public sealed record MockApplication(Guid Id, decimal Amount);

/// <summary>Persisted record: one per SSN (REQ-MOCK-02), carrying the last event identity.</summary>
public sealed record StoredCustomer(
    Guid CustomerId,
    string FullName,
    string Ssn,
    string State,
    string Address,
    string CompanyName,
    Guid ApplicationId,
    decimal Amount,
    Guid LastEventId,
    string LastEventType);

/// <summary>
/// JSON-file customer store keyed by SSN. Upsert semantics mean a repeated
/// event (redelivery, REQ-OBX-03) updates the same record instead of creating
/// a duplicate (REQ-MOCK-02). Dev-only store, guarded by a simple lock.
/// </summary>
public sealed class CustomerStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _filePath;
    private readonly object _gate = new();

    public CustomerStore(IWebHostEnvironment environment)
    {
        _filePath = Path.Combine(environment.ContentRootPath, "customers.json");
    }

    public StoredCustomer Upsert(MockEventPayload payload)
    {
        lock (_gate)
        {
            var customers = ReadAll();
            var stored = new StoredCustomer(
                payload.Customer.Id,
                payload.Customer.FullName,
                payload.Customer.Ssn,
                payload.Customer.State,
                payload.Customer.Address,
                payload.Customer.CompanyName,
                payload.Application.Id,
                payload.Application.Amount,
                payload.EventId,
                payload.EventType);

            var existing = customers.SingleOrDefault(c => c.Ssn == payload.Customer.Ssn);
            if (existing is null)
            {
                customers.Add(stored);
            }
            else
            {
                customers[customers.IndexOf(existing)] = stored;
            }

            WriteAll(customers);
            return stored;
        }
    }

    private List<StoredCustomer> ReadAll()
        => File.Exists(_filePath)
            ? JsonSerializer.Deserialize<List<StoredCustomer>>(File.ReadAllText(_filePath), JsonOptions) ?? []
            : [];

    private void WriteAll(List<StoredCustomer> customers)
        => File.WriteAllText(_filePath, JsonSerializer.Serialize(customers, JsonOptions));
}