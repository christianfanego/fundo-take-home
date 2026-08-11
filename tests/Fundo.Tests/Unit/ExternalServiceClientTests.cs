using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fundo.Domain;
using Fundo.Infrastructure;
using Xunit;

namespace Fundo.Tests.Unit;

/// <summary>
/// ExternalServiceClient verb mapping (design D3, REQ-OBX-02): outbox rows
/// with eventType created are POSTed to /customers; updated rows are PUT to
/// /customers/{customerId}. Dispatch completes ONLY on 2xx — any other status
/// is surfaced as an exception so the poller never marks the row processed.
/// </summary>
public class ExternalServiceClientTests
{
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.Created;

        public List<(HttpMethod Method, string Path)> Requests { get; } = [];

        public HttpRequestMessage? Last { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.Method, request.RequestUri!.AbsolutePath));
            Last = request;
            return Task.FromResult(new HttpResponseMessage(Status));
        }
    }

    private static OutboxMessage Message(string eventType, Guid? customerId = null)
    {
        var payload = new OutboxEventPayload(
            Guid.NewGuid(),
            eventType,
            new OutboxCustomerPayload(customerId ?? Guid.NewGuid(), "Ada Lovelace", "111-22-3333", "CA", "1 Lovelace Lane", "Analytical Engines"),
            new OutboxApplicationPayload(Guid.NewGuid(), 10000m));
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return new OutboxMessage(Guid.NewGuid(), payload.EventId, eventType, json);
    }

    private static ExternalServiceClient Client(RecordingHandler handler)
        => new(new HttpClient(handler)
        {
            BaseAddress = new Uri("http://external-mock.test/"),
        });

    [Fact]
    public async Task CreatedEvent_PostsToCustomers_WithRoundTrippablePayload()
    {
        var handler = new RecordingHandler();
        var client = Client(handler);
        var customerId = Guid.NewGuid();
        var message = Message("created", customerId);

        await client.Dispatch(message);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/customers", request.Path);
        Assert.NotNull(handler.Last!.Content);
        var body = await handler.Last.Content.ReadFromJsonAsync<OutboxEventPayload>();
        Assert.NotNull(body);
        Assert.Equal("created", body!.EventType);
        Assert.Equal(customerId, body.Customer.Id);
        Assert.Equal("111-22-3333", body.Customer.Ssn);
        Assert.Equal("1 Lovelace Lane", body.Customer.Address);
        Assert.Equal("Analytical Engines", body.Customer.CompanyName);
        Assert.Equal(10000m, body.Application.Amount);
    }

    [Fact]
    public async Task UpdatedEvent_PutsToCustomerId_WithRoundTrippablePayload()
    {
        var handler = new RecordingHandler { Status = HttpStatusCode.OK };
        var client = Client(handler);
        var customerId = Guid.NewGuid();
        var message = Message("updated", customerId);

        await client.Dispatch(message);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal($"/customers/{customerId}", request.Path);
        var body = await handler.Last!.Content!.ReadFromJsonAsync<OutboxEventPayload>();
        Assert.NotNull(body);
        Assert.Equal("updated", body!.EventType);
    }

    [Fact]
    public async Task NonSuccessStatus_Throws_SoRowStaysUnprocessed()
    {
        var handler = new RecordingHandler { Status = HttpStatusCode.InternalServerError };
        var client = Client(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.Dispatch(Message("updated")));

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
    }
}