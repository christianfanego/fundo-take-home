using Fundo.Domain;
using Xunit;

namespace Fundo.Tests.Unit;

public class DomainModelTests
{
    [Fact]
    public void Customer_StoresProfileValues()
    {
        var id = Guid.NewGuid();
        var customer = new Customer(id, "Ada Lovelace", "111-22-3333", "CA", "1 Lovelace Lane", "Analytical Engines");

        Assert.Equal(id, customer.Id);
        Assert.Equal("Ada Lovelace", customer.FullName);
        Assert.Equal("111-22-3333", customer.Ssn);
        Assert.Equal("CA", customer.State);
        Assert.Equal("1 Lovelace Lane", customer.Address);
        Assert.Equal("Analytical Engines", customer.CompanyName);
    }

    [Fact]
    public void Customer_Update_UpdatesAllProfileFields()
    {
        var customer = new Customer(Guid.NewGuid(), "Ada Lovelace", "111-22-3333", "CA", "1 Lovelace Lane", "Analytical Engines");

        customer.Update("Grace Hopper", "TX", "2 Analytical Plaza", "Analytical Engines Ltd");

        Assert.Equal("Grace Hopper", customer.FullName);
        Assert.Equal("TX", customer.State);
        Assert.Equal("2 Analytical Plaza", customer.Address);
        Assert.Equal("Analytical Engines Ltd", customer.CompanyName);
    }

    [Fact]
    public void LoanApplication_StoresIdAmountAndCustomer()
    {
        var id = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var application = new LoanApplication(id, customerId, 10000m);

        Assert.Equal(id, application.Id);
        Assert.Equal(10000m, application.RequestedAmount);
        Assert.Equal(customerId, application.CustomerId);
    }

    [Fact]
    public void OutboxMessage_StartsUnprocessedWithEnvelope()
    {
        var eventId = Guid.NewGuid();

        var message = new OutboxMessage(
            id: Guid.NewGuid(),
            eventId: eventId,
            eventType: "created",
            payload: "{\"eventId\":\"" + eventId + "\"}");

        Assert.Equal(eventId, message.EventId);
        Assert.Equal("created", message.EventType);
        Assert.False(string.IsNullOrEmpty(message.Payload));
        Assert.Null(message.ProcessedAt);
    }
}
