using Fundo.Domain;

namespace Fundo.Application;

/// <summary>
/// Result of a submit attempt: an approved outcome carries the store result,
/// a denied outcome carries the rule denial reason. Exactly one of
/// <see cref="Result"/> / <see cref="DenialReason"/> is populated.
/// </summary>
public sealed class SubmitOutcome
{
    public bool IsApproved { get; }
    public SubmitResult? Result { get; }
    public string? DenialReason { get; }

    private SubmitOutcome(bool isApproved, SubmitResult? result, string? denialReason)
    {
        IsApproved = isApproved;
        Result = result;
        DenialReason = denialReason;
    }

    public static SubmitOutcome Approved(SubmitResult result) => new(true, result, null);

    public static SubmitOutcome Denied(string reason) => new(false, null, reason);
}
