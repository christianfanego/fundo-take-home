namespace Fundo.Domain;

/// <summary>
/// Evaluates every registered rule against a request. The application is
/// approved only when all rules pass; the first denial wins and its reason
/// is returned. The engine holds no knowledge of concrete rule types, so
/// adding a rule is a new class plus a registration.
/// </summary>
public sealed class RuleEngine
{
    private readonly IReadOnlyList<ILoanRule> _rules;

    public RuleEngine(IEnumerable<ILoanRule> rules)
    {
        _rules = rules.ToArray();
    }

    public RuleResult Evaluate(LoanApplicationRequest application)
    {
        RuleResult? firstDenial = null;

        foreach (var rule in _rules)
        {
            var result = rule.Evaluate(application);
            if (result.Verdict == RuleVerdict.Denied)
            {
                firstDenial ??= result;
            }
        }

        return firstDenial ?? RuleResult.Approved();
    }
}
