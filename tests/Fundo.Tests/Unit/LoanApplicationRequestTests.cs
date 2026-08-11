using Fundo.Domain;
using Xunit;

namespace Fundo.Tests.Unit;

public class LoanApplicationRequestTests
{
    private const string Address = "1 Lovelace Lane";
    private const string CompanyName = "Analytical Engines";

    [Fact]
    public void TryCreate_WithValidPayload_SucceedsAndCapturesValues()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "CA", Address, CompanyName,
            out var request, out var errors);

        Assert.True(ok);
        Assert.NotNull(request);
        Assert.Equal("Ada Lovelace", request!.FullName);
        Assert.Equal("111-22-3333", request.Ssn);
        Assert.Equal(10000m, request.Amount);
        Assert.Equal("CA", request.State);
        Assert.Equal(Address, request.Address);
        Assert.Equal(CompanyName, request.CompanyName);
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryCreate_WithNonPositiveAmount_IsInvalid(decimal amount)
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", amount, "CA", Address, CompanyName,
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
            "Ada Lovelace", ssn, 10000m, "CA", Address, CompanyName,
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("ssn", errors.Keys);
    }

    [Fact]
    public void TryCreate_WithMissingFullName_IsInvalid()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "   ", "111-22-3333", 10000m, "CA", Address, CompanyName,
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("fullName", errors.Keys);
    }

    [Fact]
    public void TryCreate_WithMissingState_IsInvalid()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "", Address, CompanyName,
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("state", errors.Keys);
    }

    [Fact]
    public void TryCreate_WithMissingAddress_IsInvalid()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "CA", "   ", CompanyName,
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("address", errors.Keys);
    }

    [Fact]
    public void TryCreate_WithMissingCompanyName_IsInvalid()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "CA", Address, "",
            out _, out var errors);

        Assert.False(ok);
        Assert.Contains("companyName", errors.Keys);
    }

    [Fact]
    public void TryCreate_TrimsAddressAndCompanyName()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "CA", "  1 Lovelace Lane  ", "  Analytical Engines  ",
            out var request, out _);

        Assert.True(ok);
        Assert.Equal("1 Lovelace Lane", request!.Address);
        Assert.Equal("Analytical Engines", request.CompanyName);
    }

    [Fact]
    public void TryCreate_NormalizesStateToUpperCase()
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, "ca", Address, CompanyName,
            out var request, out _);

        Assert.True(ok);
        Assert.Equal("CA", request!.State);
    }
}
