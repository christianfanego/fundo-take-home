using Fundo.Domain;
using Xunit;

namespace Fundo.Tests.Unit;

public class DenyIfNewYorkRuleTests
{
    private static LoanApplicationRequest NewRequest(string state)
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", "111-22-3333", 10000m, state, "1 Lovelace Lane", "Analytical Engines",
            out var request, out _);
        Assert.True(ok);
        return request!;
    }

    [Fact]
    public void Evaluate_WithNewYorkState_DeniesWithStateNotSupported()
    {
        var rule = new DenyIfNewYorkRule();

        var result = rule.Evaluate(NewRequest("NY"));

        Assert.Equal(RuleVerdict.Denied, result.Verdict);
        Assert.Equal("State not supported", result.Reason);
    }

    [Fact]
    public void Evaluate_WithCaliforniaState_Passes()
    {
        var rule = new DenyIfNewYorkRule();

        var result = rule.Evaluate(NewRequest("CA"));

        Assert.Equal(RuleVerdict.Approved, result.Verdict);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Evaluate_WithAnotherState_Passes()
    {
        var rule = new DenyIfNewYorkRule();

        var result = rule.Evaluate(NewRequest("TX"));

        Assert.Equal(RuleVerdict.Approved, result.Verdict);
    }
}
