namespace Fundo.Domain;

/// <summary>
/// Outcome of a successful store submission: whether the customer and
/// application were newly created or updated, plus the application id.
/// </summary>
public sealed class SubmitResult
{
    public bool Created { get; }
    public Guid ApplicationId { get; }

    public SubmitResult(bool created, Guid applicationId)
    {
        Created = created;
        ApplicationId = applicationId;
    }
}
