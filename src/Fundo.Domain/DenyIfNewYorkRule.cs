namespace Fundo.Domain;

/// <summary>
/// Denies applications submitted from New York (REQ-ENG-02).
/// </summary>
public sealed class DenyIfNewYorkRule : ILoanRule
{
    public const string DenialReason = "State not supported";

    public string RuleName => "DenyIfNewYork";

    public RuleResult Evaluate(LoanApplicationRequest application)
        => application.State == "NY"
            ? RuleResult.Denied(DenialReason)
            : RuleResult.Approved();
}
