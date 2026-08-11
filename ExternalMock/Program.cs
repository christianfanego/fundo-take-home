using ExternalMock;

// Dev-only external consumer (REQ-MOCK-01/02/03): a minimal API on :5198 that
// receives outbox events from the dispatcher, persists them to a JSON file
// (customers.json), and upserts by SSN so at-least-once redelivery converges
// to exactly one record per customer.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<CustomerStore>();

var app = builder.Build();

// created → 201 (REQ-MOCK-01): a POST from the dispatcher for a new customer.
// The store upserts by SSN (REQ-MOCK-02), so a redelivered POST still yields
// exactly one record.
app.MapPost("/customers", (MockEventPayload payload, CustomerStore store) =>
{
    if (payload.EventType != "created")
    {
        // REQ-MOCK-03: unknown eventType → 400.
        return Results.BadRequest(new { error = $"eventType must be 'created', got '{payload.EventType}'" });
    }

    var customer = store.Upsert(payload);
    return Results.Created($"/customers/{customer.CustomerId}", customer);
});

// updated → 200 (REQ-MOCK-01): a PUT from the dispatcher for a returning
// customer; the store records the eventId and the customer/application
// sections (REQ-MOCK-03).
app.MapPut("/customers/{id:guid}", (Guid id, MockEventPayload payload, CustomerStore store) =>
{
    if (payload.EventType != "updated")
    {
        return Results.BadRequest(new { error = $"eventType must be 'updated', got '{payload.EventType}'" });
    }

    return Results.Ok(store.Upsert(payload));
});

app.Run();