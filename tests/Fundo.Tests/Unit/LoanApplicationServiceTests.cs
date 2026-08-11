using Fundo.Application;
using Fundo.Domain;
using Fundo.Tests.Unit.Fakes;
using Xunit;

namespace Fundo.Tests.Unit;

/// <summary>
/// Orchestration contract of LoanApplicationService: rule denial short-circuits
/// persistence; approval goes through the store exactly once.
/// </summary>
public class LoanApplicationServiceTests
{
    private sealed class RecordingStore : ILoanApplicationStore
    {
        public int SubmitCalls { get; private set; }

        public SubmitResult Submit(LoanApplicationRequest request)
        {
            SubmitCalls++;
            return new SubmitResult(true, Guid.NewGuid());
        }
    }

    private static LoanApplicationRequest NewRequest(string state = "CA", string ssn = "111-22-3333")
    {
        var ok = LoanApplicationRequest.TryCreate("Ada Lovelace", ssn, 10000m, state, "1 Lovelace Lane", "Analytical Engines", out var request, out _);
        Assert.True(ok);
        return request!;
    }

    private static LoanApplicationService NewService(ILoanApplicationStore store)
    {
        var engine = new RuleEngine(new ILoanRule[]
        {
            new DenyIfNewYorkRule(),
            new DenyIfBlacklistedSsnRule(new FakeSsnBlacklist("777-88-9999")),
        });
        return new LoanApplicationService(engine, store);
    }

    [Fact]
    public void Submit_NewYorkApplication_IsDeniedAndStoreNotCalled()
    {
        var store = new RecordingStore();
        var service = NewService(store);

        var outcome = service.Submit(NewRequest(state: "NY"));

        Assert.False(outcome.IsApproved);
        Assert.Equal("State not supported", outcome.DenialReason);
        Assert.Equal(0, store.SubmitCalls);
    }

    [Fact]
    public void Submit_BlacklistedSsn_IsDeniedWithReasonAndStoreNotCalled()
    {
        var store = new RecordingStore();
        var service = NewService(store);

        var outcome = service.Submit(NewRequest(ssn: "777-88-9999"));

        Assert.False(outcome.IsApproved);
        Assert.Equal("SSN on blacklist", outcome.DenialReason);
        Assert.Equal(0, store.SubmitCalls);
    }

    [Fact]
    public void Submit_ValidApplication_IsApprovedAndPersistedViaStoreOnce()
    {
        var store = new RecordingStore();
        var service = NewService(store);

        var outcome = service.Submit(NewRequest());

        Assert.True(outcome.IsApproved);
        Assert.NotNull(outcome.Result);
        Assert.Equal(1, store.SubmitCalls);
    }
}
