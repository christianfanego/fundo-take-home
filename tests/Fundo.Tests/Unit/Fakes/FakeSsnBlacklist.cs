using Fundo.Domain;

namespace Fundo.Tests.Unit.Fakes;

/// <summary>
/// In-memory ISsnBlacklist for unit tests.
/// </summary>
public sealed class FakeSsnBlacklist : ISsnBlacklist
{
    private readonly HashSet<string> _ssns;

    public FakeSsnBlacklist(params string[] ssns)
    {
        _ssns = new HashSet<string>(ssns, StringComparer.Ordinal);
    }

    public bool Contains(string ssn) => _ssns.Contains(ssn);
}
