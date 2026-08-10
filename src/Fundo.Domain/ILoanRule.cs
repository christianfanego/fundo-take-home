namespace Fundo.Domain;

/// <summary>
/// A single loan decision rule. Adding a rule must require only a new class
/// plus one DI registration — never a change to the engine or existing rules.
/// </summary>
public interface ILoanRule
{
    string RuleName { get; }

    RuleResult Evaluate(LoanApplicationRequest application);
}
