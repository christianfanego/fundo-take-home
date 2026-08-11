using Fundo.Domain;
using Xunit;

namespace Fundo.Tests.Unit;

public class RuleEngineTests
{
    private static LoanApplicationRequest NewRequest(string state = "CA", string ssn = "111-22-3333", decimal amount = 10000m)
    {
        var ok = LoanApplicationRequest.TryCreate(
            "Ada Lovelace", ssn, amount, state, "1 Lovelace Lane", "Analytical Engines",
            out var request, out _);
        Assert.True(ok);
        return request!;
    }

    private sealed class PassRule : ILoanRule
    {
        public string RuleName => "Pass";
        public RuleResult Evaluate(LoanApplicationRequest application) => RuleResult.Approved();
    }

    private sealed class DenyRule : ILoanRule
    {
        public string RuleName { get; }
        private readonly string _reason;

        public DenyRule(string name, string reason)
        {
            RuleName = name;
            _reason = reason;
        }

        public RuleResult Evaluate(LoanApplicationRequest application) => RuleResult.Denied(_reason);
    }

    private sealed class CountingRule : ILoanRule
    {
        public string RuleName => "Counting";
        public int Evaluations { get; private set; }

        public RuleResult Evaluate(LoanApplicationRequest application)
        {
            Evaluations++;
            return RuleResult.Approved();
        }
    }

    /// <summary>
    /// A rule type that lives only in this test file — the engine must be able
    /// to evaluate it without any engine-side knowledge (Open/Closed proof).
    /// </summary>
    private sealed class EvenAmountRule : ILoanRule
    {
        public string RuleName => "EvenAmount";

        public RuleResult Evaluate(LoanApplicationRequest application)
            => application.Amount % 2 == 0
                ? RuleResult.Denied("Even amounts not supported")
                : RuleResult.Approved();
    }

    [Fact]
    public void Evaluate_WithNoRules_Approves()
    {
        var engine = new RuleEngine([]);

        var result = engine.Evaluate(NewRequest());

        Assert.Equal(RuleVerdict.Approved, result.Verdict);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Evaluate_WhenAllRulesPass_Approves()
    {
        var engine = new RuleEngine(new ILoanRule[] { new PassRule(), new PassRule() });

        var result = engine.Evaluate(NewRequest());

        Assert.Equal(RuleVerdict.Approved, result.Verdict);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Evaluate_WhenAnyRuleDenies_DeniesWithThatReason()
    {
        var engine = new RuleEngine(new ILoanRule[] { new PassRule(), new DenyRule("DenyA", "Reason A") });

        var result = engine.Evaluate(NewRequest());

        Assert.Equal(RuleVerdict.Denied, result.Verdict);
        Assert.Equal("Reason A", result.Reason);
    }

    [Fact]
    public void Evaluate_WhenMultipleRulesDeny_FirstDenialReasonWins()
    {
        var engine = new RuleEngine(new ILoanRule[]
        {
            new DenyRule("DenyA", "Reason A"),
            new DenyRule("DenyB", "Reason B"),
        });

        var result = engine.Evaluate(NewRequest());

        Assert.Equal(RuleVerdict.Denied, result.Verdict);
        Assert.Equal("Reason A", result.Reason);
    }

    [Fact]
    public void Evaluate_EvaluatesEveryRegisteredRule()
    {
        var first = new CountingRule();
        var second = new CountingRule();
        var third = new CountingRule();
        var engine = new RuleEngine(new ILoanRule[] { first, second, third });

        engine.Evaluate(NewRequest());

        Assert.Equal(1, first.Evaluations);
        Assert.Equal(1, second.Evaluations);
        Assert.Equal(1, third.Evaluations);
    }

    [Fact]
    public void Evaluate_AcceptsRuleTypeUnknownToEngine()
    {
        var engine = new RuleEngine(new ILoanRule[] { new PassRule(), new EvenAmountRule() });

        var denied = engine.Evaluate(NewRequest());
        var approved = engine.Evaluate(NewRequest(amount: 10001m));

        Assert.Equal(RuleVerdict.Denied, denied.Verdict);
        Assert.Equal("Even amounts not supported", denied.Reason);
        Assert.Equal(RuleVerdict.Approved, approved.Verdict);
    }
}
