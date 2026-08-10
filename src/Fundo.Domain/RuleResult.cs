namespace Fundo.Domain;

/// <summary>
/// Outcome of evaluating a single rule against a loan application request.
/// </summary>
public sealed class RuleResult
{
    public RuleVerdict Verdict { get; }
    public string? Reason { get; }

    private RuleResult(RuleVerdict verdict, string? reason)
    {
        Verdict = verdict;
        Reason = reason;
    }

    public static RuleResult Approved() => new(RuleVerdict.Approved, null);

    public static RuleResult Denied(string reason) => new(RuleVerdict.Denied, reason);
}
