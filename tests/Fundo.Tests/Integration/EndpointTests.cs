using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fundo.Api;
using Fundo.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Fundo.Tests.Integration;

/// <summary>
/// Endpoint contract (design D2 — user-confirmed, supersedes spec's "200 =
/// denied"): 201 new / 200 updated / 422 rule denial / 400 invalid. Denied and
/// invalid submissions persist ZERO rows (REQ-API-01/02, REQ-OBX-01).
/// </summary>
public class EndpointTests
{
    private sealed record SubmitResponse(Guid ApplicationId, decimal Amount, string Status);

    private sealed record DenialResponse(string Decision, string Reason);

    private sealed record ValidationErrorResponse(Dictionary<string, string> Errors);

    private static SubmitLoanApplicationRequest NewPayload(
        string fullName = "Ada Lovelace",
        string ssn = "111-22-3333",
        decimal amount = 10000m,
        string state = "CA",
        string address = "1 Lovelace Lane",
        string companyName = "Analytical Engines")
        => new(fullName, ssn, amount, state, address, companyName);

    [Fact]
    public async Task Submit_ValidNewCustomer_Returns201AndPersistsThreeRows()
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/loan-applications", NewPayload());
        var body = await response.Content.ReadFromJsonAsync<SubmitResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body!.ApplicationId);
        Assert.Equal(10000m, body.Amount);
        Assert.Equal("Approved", body.Status);

        await using var db = factory.OpenDb();
        Assert.Equal(1, await db.Customers.CountAsync());
        Assert.Equal(1, await db.Applications.CountAsync());
        var customer = await db.Customers.SingleAsync();
        Assert.Equal("1 Lovelace Lane", customer.Address);
        Assert.Equal("Analytical Engines", customer.CompanyName);
        var outbox = await db.OutboxMessages.SingleAsync();
        Assert.Equal("created", outbox.EventType);
        Assert.Null(outbox.ProcessedAt);

        // The new profile fields must also reach the outbox event payload
        // (REQ-MOCK-03 contract extended): the mock stores them verbatim.
        var payload = JsonSerializer.Deserialize<OutboxEventPayload>(
            outbox.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(payload);
        Assert.Equal("1 Lovelace Lane", payload!.Customer.Address);
        Assert.Equal("Analytical Engines", payload.Customer.CompanyName);
    }

    [Fact]
    public async Task Submit_NewYorkApplication_Returns422AndPersistsZeroRows()
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/loan-applications", NewPayload(ssn: "444-55-6666", state: "NY"));
        var body = await response.Content.ReadFromJsonAsync<DenialResponse>();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Denied", body!.Decision);
        Assert.Equal("State not supported", body.Reason);

        await using var db = factory.OpenDb();
        Assert.Equal(0, await db.Customers.CountAsync());
        Assert.Equal(0, await db.Applications.CountAsync());
        Assert.Equal(0, await db.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Submit_BlacklistedSsn_Returns422AndPersistsZeroRows()
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/loan-applications", NewPayload(ssn: "777-88-9999"));
        var body = await response.Content.ReadFromJsonAsync<DenialResponse>();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Denied", body!.Decision);
        Assert.Equal("SSN on blacklist", body.Reason);

        await using var db = factory.OpenDb();
        Assert.Equal(0, await db.Customers.CountAsync());
        Assert.Equal(0, await db.Applications.CountAsync());
        Assert.Equal(0, await db.OutboxMessages.CountAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public async Task Submit_NonPositiveAmount_Returns400WithFieldErrorAndZeroRows(decimal amount)
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/loan-applications", NewPayload(amount: amount));
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(body);
        Assert.True(body!.Errors.ContainsKey("amount"));
        Assert.NotEmpty(body.Errors["amount"]);

        await using var db = factory.OpenDb();
        Assert.Equal(0, await db.Customers.CountAsync());
        Assert.Equal(0, await db.Applications.CountAsync());
        Assert.Equal(0, await db.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Submit_MalformedSsn_Returns400WithFieldErrorAndZeroRows()
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/loan-applications", NewPayload(ssn: "123-45-678"));
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(body);
        Assert.True(body!.Errors.ContainsKey("ssn"));

        await using var db = factory.OpenDb();
        Assert.Equal(0, await db.Customers.CountAsync());
        Assert.Equal(0, await db.Applications.CountAsync());
        Assert.Equal(0, await db.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Submit_SameSsnTwice_SecondReturns200AndUpdatesSingleCustomerAndApplication()
    {
        using var factory = new FundoFactory();
        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/loan-applications", NewPayload());
        var second = await client.PostAsJsonAsync("/api/loan-applications", NewPayload(amount: 20000m));
        var secondBody = await second.Content.ReadFromJsonAsync<SubmitResponse>();

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.NotNull(secondBody);
        Assert.Equal(20000m, secondBody!.Amount);
        Assert.Equal("Approved", secondBody.Status);

        await using var db = factory.OpenDb();
        var customer = await db.Customers.SingleAsync();
        var application = await db.Applications.SingleAsync();
        Assert.Equal(1, await db.Customers.CountAsync());
        Assert.Equal(1, await db.Applications.CountAsync());
        Assert.Equal("111-22-3333", customer.Ssn);
        Assert.Equal(20000m, application.RequestedAmount);
        Assert.Equal(
            new[] { "created", "updated" },
            await db.OutboxMessages.Select(o => o.EventType).OrderBy(e => e).ToListAsync());
    }
}
