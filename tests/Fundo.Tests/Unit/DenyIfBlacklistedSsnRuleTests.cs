using Fundo.Domain;
using Fundo.Tests.Unit.Fakes;
using Xunit;

namespace Fundo.Tests.Unit;

public class DenyIfBlacklistedSsnRuleTests
{
    private static LoanApplicationRequest NewRequest(string ssn)
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", ssn, 10000m, "CA", "1 Lovelace Lane", "Analytical Engines",
            out var request, out _);
        Assert.True(ok);
        return request!;
    }

    [Fact]
    public void Evaluate_WithBlacklistedSsn_DeniesWithBlacklistReason()
    {
        var blacklist = new FakeSsnBlacklist("777-88-9999");
        var rule = new DenyIfBlacklistedSsnRule(blacklist);

        var result = rule.Evaluate(NewRequest("777-88-9999"));

        Assert.Equal(RuleVerdict.Denied, result.Verdict);
        Assert.Equal("SSN on blacklist", result.Reason);
    }

    [Fact]
    public void Evaluate_WithNonBlacklistedSsn_Passes()
    {
        var blacklist = new FakeSsnBlacklist("777-88-9999");
        var rule = new DenyIfBlacklistedSsnRule(blacklist);

        var result = rule.Evaluate(NewRequest("111-22-3333"));

        Assert.Equal(RuleVerdict.Approved, result.Verdict);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Evaluate_WithAnotherNonBlacklistedSsn_Passes()
    {
        var blacklist = new FakeSsnBlacklist("777-88-9999");
        var rule = new DenyIfBlacklistedSsnRule(blacklist);

        var result = rule.Evaluate(NewRequest("444-55-6666"));

        Assert.Equal(RuleVerdict.Approved, result.Verdict);
    }
}
