using Fundo.Domain;

namespace Fundo.Application;

/// <summary>
/// Orchestrates a loan application submission: evaluate every registered rule
/// first — any denial short-circuits persistence — then hand the approved
/// request to the transactional store.
/// </summary>
public sealed class LoanApplicationService
{
    private readonly RuleEngine _ruleEngine;
    private readonly ILoanApplicationStore _store;

    public LoanApplicationService(RuleEngine ruleEngine, ILoanApplicationStore store)
    {
        _ruleEngine = ruleEngine;
        _store = store;
    }

    public SubmitOutcome Submit(LoanApplicationRequest application)
    {
        var verdict = _ruleEngine.Evaluate(application);

        if (verdict.Verdict == RuleVerdict.Denied)
        {
            return SubmitOutcome.Denied(verdict.Reason ?? "Denied");
        }

        return SubmitOutcome.Approved(_store.Submit(application));
    }
}
