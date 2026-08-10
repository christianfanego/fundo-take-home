namespace Fundo.Domain;

/// <summary>
/// Denies applications whose SSN is on the blacklist (REQ-ENG-03). Reads the
/// blacklist only through the ISsnBlacklist port.
/// </summary>
public sealed class DenyIfBlacklistedSsnRule : ILoanRule
{
    public const string DenialReason = "SSN on blacklist";

    private readonly ISsnBlacklist _blacklist;

    public DenyIfBlacklistedSsnRule(ISsnBlacklist blacklist)
    {
        _blacklist = blacklist;
    }

    public string RuleName => "DenyIfBlacklistedSsn";

    public RuleResult Evaluate(LoanApplicationRequest application)
        => _blacklist.Contains(application.Ssn)
            ? RuleResult.Denied(DenialReason)
            : RuleResult.Approved();
}
