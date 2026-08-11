using System.Text.Json;
using Fundo.Domain;

namespace Fundo.Infrastructure;

/// <summary>
/// Adds an outbox row to the unit of work. The row is NOT saved here — it is
/// committed by the store's single SaveChanges (REQ-OBX-01).
/// </summary>
public sealed class OutboxWriter : IOutboxWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly FundoDbContext _db;

    public OutboxWriter(FundoDbContext db)
    {
        _db = db;
    }

    public void Enqueue(Guid eventId, string eventType, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        _db.OutboxMessages.Add(new OutboxMessage(Guid.NewGuid(), eventId, eventType, json));
    }
}
