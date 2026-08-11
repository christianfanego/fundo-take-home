using System.Net.Http.Json;
using System.Text.Json;
using Fundo.Application;
using Fundo.Domain;

namespace Fundo.Infrastructure;

/// <summary>
/// IDispatchOutbox over HTTP (design D3, REQ-OBX-02/03): maps outbox rows to
/// ExternalMock endpoints — created → POST /customers (201), updated → PUT
/// /customers/{customerId} (200). Completes ONLY on a 2xx response; any other
/// status throws so the poller never marks the row processed. Payload is the
/// REQ-MOCK-03 shape serialized by OutboxWriter (Web/camelCase defaults).
/// </summary>
public sealed class ExternalServiceClient : IDispatchOutbox
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public ExternalServiceClient(HttpClient http)
    {
        _http = http;
    }

    public async Task Dispatch(OutboxMessage message)
    {
        var payload = JsonSerializer.Deserialize<OutboxEventPayload>(message.Payload, JsonOptions)
            ?? throw new InvalidOperationException($"Outbox {message.Id}: payload is not a valid OutboxEventPayload.");

        // The request (and its content) is deliberately NOT disposed here: the
        // caller owns the request lifecycle, and recording handlers in tests
        // inspect the sent body after Dispatch completes.
        var request = BuildRequest(payload);
        using var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"ExternalMock responded {(int)response.StatusCode} for {payload.EventType} event {payload.EventId}.");
        }
    }

    private static HttpRequestMessage BuildRequest(OutboxEventPayload payload)
    {
        var content = JsonContent.Create(payload, options: JsonOptions);

        return payload.EventType switch
        {
            "created" => new HttpRequestMessage(HttpMethod.Post, "customers") { Content = content },
            "updated" => new HttpRequestMessage(HttpMethod.Put, $"customers/{payload.Customer.Id}") { Content = content },
            _ => throw new InvalidOperationException(
                $"Outbox event type '{payload.EventType}' is not supported; expected 'created' or 'updated'."),
        };
    }
}