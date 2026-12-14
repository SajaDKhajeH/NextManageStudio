using Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;
using Xunit;

namespace Studio.UnitTests.Payments;

public class PaymentSplitTests
{
    private const long A = 1, B = 2;

    private static PaymentSplit.Allocation Inv(long project, string code, decimal amount) => new(project, code, amount, true);

    // 10M recorded for A: 6M settles A's invoice, 4M settles B's invoice.
    private static readonly PaymentSplit.Allocation[] Rows = { Inv(A, "A", 6_000_000), Inv(B, "B", 4_000_000) };

    private static (List<PaymentPartDto> Parts, decimal This) For(long current, bool own) =>
        PaymentSplit.Build(10_000_000, A, "A", true, false, own, Rows, current) is var r ? (r.Parts, r.ThisProjectAmount) : default;

    [Fact]
    public void RecordedProject_CountsOnlyItsOwnShare_AndShowsTheOthers()
    {
        var (parts, mine) = For(A, own: true);
        Assert.Equal(6_000_000, mine);
        Assert.Equal(2, parts.Count);
        Assert.True(parts[0].IsCurrentProject);
        Assert.Equal(4_000_000, parts.Single(p => !p.IsCurrentProject).Amount);
    }

    [Fact]
    public void OtherProject_CountsOnlyWhatPaidItsInvoices()
    {
        var (parts, mine) = For(B, own: false);
        Assert.Equal(4_000_000, mine);
        Assert.Equal(6_000_000, parts.Single(p => !p.IsCurrentProject).Amount);
        Assert.Equal(10_000_000, parts.Sum(p => p.Amount));
    }

    [Fact]
    public void PaymentWithoutAllocations_IsNotSplit_AndCountsInFull()
    {
        var r = PaymentSplit.Build(5_000_000, A, "A", true, false, true, [], A);
        Assert.Equal(5_000_000, r.ThisProjectAmount);
        Assert.DoesNotContain(r.Parts, p => !p.IsCurrentProject);
    }

    [Fact]
    public void FreeCreditRemainder_IsShownAndNotCounted()
    {
        var r = PaymentSplit.Build(10_000_000, A, "A", false, true, true, [Inv(A, "A", 6_000_000)], A);
        Assert.Equal(6_000_000, r.ThisProjectAmount);
        Assert.Contains(r.Parts, p => p.IsFreeCredit && p.Amount == 4_000_000);
    }

    [Fact]
    public void UnexplainedRemainder_CountsForTheProjectItWasRecordedFor()
    {
        var own = PaymentSplit.Build(10_000_000, A, "A", false, false, true, [Inv(A, "A", 6_000_000)], A);
        var other = PaymentSplit.Build(10_000_000, A, "A", false, false, false, [Inv(B, "B", 6_000_000)], B);
        Assert.Equal(10_000_000, own.ThisProjectAmount);
        Assert.Equal(6_000_000, other.ThisProjectAmount);
    }

    [Fact]
    public void NoProjectContext_KeepsTheFullAmount()
    {
        var r = PaymentSplit.Build(10_000_000, A, "A", true, false, false, Rows, null);
        Assert.Equal(10_000_000, r.ThisProjectAmount);
    }
}
