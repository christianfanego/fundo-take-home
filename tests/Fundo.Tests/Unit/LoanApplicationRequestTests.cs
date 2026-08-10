using Fundo.Domain;
using Xunit;

namespace Fundo.Tests.Unit;

public class LoanApplicationRequestTests
{
    [Fact]
    public void TryCreate_WithValidPayload_SucceedsAndCapturesValues()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "CA",
            out var request, out var errors);

        Assert.True(ok);
        Assert.NotNull(request);
        Assert.Equal("Ada Lovelace", request!.FullName);
        Assert.Equal("111-22-3333", request.Ssn);
        Assert.Equal(10000m, request.Amount);
        Assert.Equal("CA", request.State);
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryCreate_WithNonPositiveAmount_IsInvalid(decimal amount)
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", amount, "CA",
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("amount", errors.Keys);
    }

    [Theory]
    [InlineData("111223333")]
    [InlineData("111-22-333")]
    [InlineData("111-2-3333")]
    [InlineData("abc-22-3333")]
    [InlineData("")]
    public void TryCreate_WithMalformedSsn_IsInvalid(string ssn)
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", ssn, 10000m, "CA",
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("ssn", errors.Keys);
    }

    [Fact]
    public void TryCreate_WithMissingFullName_IsInvalid()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "   ", "111-22-3333", 10000m, "CA",
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("fullName", errors.Keys);
    }

    [Fact]
    public void TryCreate_WithMissingState_IsInvalid()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "",
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("state", errors.Keys);
    }

    [Fact]
    public void TryCreate_NormalizesStateToUpperCase()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "ca",
            out var request, out _);

        Assert.True(ok);
        Assert.Equal("CA", request!.State);
    }
}
