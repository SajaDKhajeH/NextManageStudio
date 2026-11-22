using Studio.Application.Features.Cheques;
using Studio.Application.Features.Cheques.Commands.ChangeChequeStatus;
using Studio.Application.Features.Cheques.Commands.CreateChequeBatch;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Payments;

/// <summary>FE-HIGH-06: cheque lifecycle, history diff and request validation.</summary>
public class ChequeRulesTests
{
    [Fact]
    public void A_new_cheque_is_pending_and_not_yet_money()
    {
        var c = new Cheque();
        Assert.Equal(ChequeStatuses.Pending, c.Status);
        Assert.Null(c.ClearedTransactionId);
        Assert.True(c.IsEditable);
        Assert.True(c.IsDeletable);
    }

    [Fact]
    public void Clearing_links_the_payment_and_is_final()
    {
        var c = new Cheque();
        var payment = new Transaction();
        Assert.True(c.TryClear("1405/09/01", 7, payment));

        Assert.Equal(ChequeStatuses.Cleared, c.Status);
        Assert.Same(payment, c.ClearedTransaction);
        Assert.Equal(7, c.CashBankId);
        Assert.False(c.IsEditable);
        Assert.False(c.IsDeletable);
        Assert.Empty(Cheque.AllowedNext(ChequeStatuses.Cleared));
        Assert.False(c.TryChangeStatus(ChequeStatuses.Bounced));
        Assert.False(c.TryClear("1405/09/02", 7, new Transaction()));
    }

    [Fact]
    public void Bounced_can_be_represented_or_returned_and_returned_is_final()
    {
        var c = new Cheque();
        Assert.True(c.TryChangeStatus(ChequeStatuses.Bounced));
        Assert.True(c.IsEditable);
        Assert.True(c.TryChangeStatus(ChequeStatuses.Pending));
        Assert.True(c.TryChangeStatus(ChequeStatuses.Returned));
        Assert.False(c.IsEditable);
        Assert.Empty(Cheque.AllowedNext(ChequeStatuses.Returned));
    }

    [Fact]
    public void Clearing_only_happens_through_TryClear_and_every_change_bumps_the_version()
    {
        var c = new Cheque();
        Assert.False(c.TryChangeStatus(ChequeStatuses.Cleared));
        var v = c.Version;
        c.TryChangeStatus(ChequeStatuses.Bounced);
        Assert.Equal(v + 1, c.Version);
        c.Touch();
        Assert.Equal(v + 2, c.Version);
    }

    [Theory]
    [InlineData("1405/9/1", "1405/09/01")]
    [InlineData("۱۴۰۵/۰۹/۲۰", "1405/09/20")]
    [InlineData("1405-09-20", "1405/09/20")]
    [InlineData("1405/13/01", null)]
    [InlineData("", null)]
    public void Dates_are_normalized_to_sortable_text(string input, string expected)
        => Assert.Equal(expected, ChequeRules.NormalizeDate(input));

    [Fact]
    public void History_diff_lists_only_changed_fields()
    {
        var c = new Cheque { Amount = 100, OwnerName = "A", CheckNumber = "1", BankName = "B", DueDate = "1405/09/01" };
        var before = ChequeRules.Snapshot(c);
        c.Amount = 200;
        c.OwnerName = "A";
        var diff = ChequeRules.Diff(before, ChequeRules.Snapshot(c));

        var change = Assert.Single(diff);
        Assert.Equal("amount", change.Field);
        Assert.Equal("100", change.OldValue);
        Assert.Equal("200", change.NewValue);
    }

    [Fact]
    public void Batch_total_must_match_and_items_must_be_complete()
    {
        var ok = new CreateChequeBatchCommand
        {
            FamilyId = 1,
            CashBankId = 2,
            PayTypeId = 3,
            Date = "1405/08/20",
            Time = "10:30",
            Price = 300,
            Checks =
            [
                new() { Amount = 100, CheckNumber = "1", BankName = "B", OwnerName = "O", DueDate = "1405/09/01" },
                new() { Amount = 200, CheckNumber = "2", BankName = "B", OwnerName = "O", DueDate = "1405/10/01" }
            ]
        };
        var v = new CreateChequeBatchCommandValidator();
        Assert.True(v.Validate(ok).IsValid);

        ok.Price = 301;
        Assert.False(v.Validate(ok).IsValid);
        ok.Price = 300;
        ok.Checks[0].DueDate = "1405/13/40";
        Assert.False(v.Validate(ok).IsValid);
        ok.Checks[0].DueDate = "1405/09/01";
        ok.FamilyId = null;
        Assert.False(v.Validate(ok).IsValid); // no customer/project/invoice/schedule context
    }

    [Fact]
    public void Clearing_requires_date_account_and_reason()
    {
        var v = new ChangeChequeStatusCommandValidator();
        var cmd = new ChangeChequeStatusCommand { ChequeId = 1, ExpectedVersion = 1, NewStatus = "Cleared", Note = "وصول" };
        Assert.False(v.Validate(cmd).IsValid);

        cmd.ClearedDate = "1405/09/01";
        cmd.CashBankId = 4;
        Assert.True(v.Validate(cmd).IsValid);

        cmd.Note = "";
        Assert.False(v.Validate(cmd).IsValid);
        cmd.Note = "x";
        cmd.NewStatus = "Overdue"; // computed, never stored
        Assert.False(v.Validate(cmd).IsValid);
    }
}
