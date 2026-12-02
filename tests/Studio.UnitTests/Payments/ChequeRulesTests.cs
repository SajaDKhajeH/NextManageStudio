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
    public void A_new_cheque_is_pending_without_a_payment_until_one_is_recorded()
    {
        var c = new Cheque();
        Assert.Equal(ChequeStatuses.Pending, c.Status);
        Assert.False(c.HasPayment);
        Assert.False(c.HasActivePayment);
        Assert.True(c.IsEditable);
        Assert.True(c.IsDeletable);
    }

    [Fact]
    public void Receipt_records_the_payment_once()
    {
        var c = new Cheque();
        var payment = new Transaction();
        Assert.True(c.TryRecordPayment(payment));
        Assert.Same(payment, c.PaymentTransaction);
        Assert.True(c.HasActivePayment);
        Assert.Equal(ChequeStatuses.Pending, c.Status);

        Assert.False(c.TryRecordPayment(new Transaction())); // a retry can never book the money twice
        Assert.Same(payment, c.PaymentTransaction);
    }

    [Fact]
    public void Clearing_is_status_only_keeps_the_same_payment_and_is_final()
    {
        var c = new Cheque { CashBankId = 7 };
        var payment = new Transaction();
        c.TryRecordPayment(payment);
        var version = c.Version;

        Assert.True(c.TryClear("1405/09/01"));
        Assert.Equal(ChequeStatuses.Cleared, c.Status);
        Assert.Equal("1405/09/01", c.ClearedDate);
        Assert.Same(payment, c.PaymentTransaction);   // no second payment
        Assert.False(c.IsPaymentReversed);             // no reversal either
        Assert.True(c.HasActivePayment);
        Assert.Equal(7, c.CashBankId);                 // the account stays the one booked at receipt
        Assert.Equal(version + 1, c.Version);
        Assert.False(c.IsEditable);
        Assert.False(c.IsDeletable);
        Assert.Empty(Cheque.AllowedNext(ChequeStatuses.Cleared));
        Assert.False(c.TryChangeStatus(ChequeStatuses.Bounced));
        Assert.False(c.TryClear("1405/09/02"));
        Assert.False(c.TryRecordPayment(new Transaction()));
        Assert.Same(payment, c.PaymentTransaction);
    }

    [Fact]
    public void A_cheque_without_a_payment_cannot_be_cleared()
        => Assert.False(new Cheque().TryClear("1405/09/01"));

    [Fact]
    public void The_payment_is_reversed_exactly_once()
    {
        var c = new Cheque();
        var payment = new Transaction();
        var reversal = new Transaction();
        c.TryRecordPayment(payment);

        Assert.True(c.TryReversePayment(reversal));
        Assert.True(c.IsPaymentReversed);
        Assert.False(c.HasActivePayment);
        Assert.Same(payment, c.PaymentTransaction);   // history is kept
        Assert.Same(reversal, c.ReversalTransaction);

        Assert.False(c.TryReversePayment(new Transaction())); // retry / Bounced -> Returned: nothing left to reverse
        Assert.Same(reversal, c.ReversalTransaction);
        Assert.False(new Cheque().TryReversePayment(new Transaction())); // never paid, nothing to cancel
    }

    [Fact]
    public void Representing_a_bounced_cheque_records_a_new_payment_and_clears_the_reversal()
    {
        var c = new Cheque();
        c.TryRecordPayment(new Transaction());
        c.TryReversePayment(new Transaction());
        c.TryChangeStatus(ChequeStatuses.Bounced);
        Assert.False(c.HasActivePayment);

        var again = new Transaction();
        Assert.True(c.TryRecordPayment(again));
        Assert.True(c.TryChangeStatus(ChequeStatuses.Pending));
        Assert.Same(again, c.PaymentTransaction);
        Assert.False(c.IsPaymentReversed);
        Assert.True(c.HasActivePayment);
    }

    [Fact]
    public void Reversal_is_a_negative_credit_that_restores_the_debt_and_keeps_the_original()
    {
        var cheque = new Cheque { CheckNumber = "123", BankName = "Bank" };
        var original = new Transaction
        {
            FamilyId = 5, ProjectId = 9, InvoiceId = 3, ScheduleId = null, PayTypeId = 2, CashBankId = 4,
            PayRegard = PayRegards.CustomerPay, BedPrice = 0, BesPrice = 700, TrackingCode = "123"
        };
        var invoicePrice = new Transaction { FamilyId = 5, BedPrice = 1000, BesPrice = 0, PayRegard = PayRegards.InvoicePrice };

        var reversal = ChequePayments.BuildReversal(cheque, original, new DateTime(2026, 11, 22, 10, 30, 0), "bounced");

        Assert.Equal(-700, reversal.BesPrice);
        Assert.Equal(0, reversal.BedPrice);
        Assert.Equal((original.FamilyId, original.ProjectId, original.InvoiceId, original.PayTypeId, original.CashBankId, original.PayRegard),
            (reversal.FamilyId, reversal.ProjectId, reversal.InvoiceId, reversal.PayTypeId, reversal.CashBankId, reversal.PayRegard));
        Assert.Contains("123", reversal.Description);
        Assert.Contains("bounced", reversal.Description);
        Assert.Empty(reversal.DomainEvents); // no payment SMS for a reversal

        // Debt = sum(Bed - Bes): 1000 -> 300 after the payment -> 1000 again after the reversal; the original row stays.
        static decimal Debt(params Transaction[] rows) => rows.Sum(t => t.BedPrice - t.BesPrice);
        Assert.Equal(300, Debt(invoicePrice, original));
        Assert.Equal(1000, Debt(invoicePrice, original, reversal));
        Assert.Equal(0, new[] { original, reversal }.Sum(t => t.BesPrice)); // "paid so far" sums net to zero
    }

    [Fact]
    public void The_payment_request_mirrors_the_cheque_like_Pay_Create()
    {
        var cheque = new Cheque
        {
            FamilyId = 5, ProjectId = 9, InvoiceId = 3, ScheduleId = 8, CashBankId = 4, PayTypeId = 2, Amount = 700,
            CheckNumber = "123", BankName = "Bank", PaymentPurpose = ShortUrlPaymentTypes.ScheduleDeposit
        };
        var req = ChequePayments.BuildPaymentRequest(cheque, "1405/09/01", "10:30", ChequePayments.ReceiptDescription(cheque, "x"));

        Assert.Equal((5L, 9L, 3L, 8L, 4L, 2L, 700m), (req.FamilyId, req.ProjectId, req.InvoiceId, req.ScheduleId, req.CashBankId, req.PayTypeId, req.Price));
        Assert.Equal("1405/09/01", req.Date);
        Assert.Equal("10:30", req.Time);
        Assert.Equal("123", req.TrackingCode);
        Assert.Equal(ShortUrlPaymentTypes.ScheduleDeposit, req.ShortUrlPaymentType);
        Assert.Contains("123", req.Desc);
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
    public void Clearing_requires_date_and_reason_but_no_account()
    {
        var v = new ChangeChequeStatusCommandValidator();
        var cmd = new ChangeChequeStatusCommand { ChequeId = 1, ExpectedVersion = 1, NewStatus = "Cleared", Note = "وصول" };
        Assert.False(v.Validate(cmd).IsValid);

        cmd.ClearedDate = "1405/09/01"; // the account was fixed when the cheque was received
        Assert.True(v.Validate(cmd).IsValid);

        cmd.Note = "";
        Assert.False(v.Validate(cmd).IsValid);
        cmd.Note = "x";
        cmd.NewStatus = "Overdue"; // computed, never stored
        Assert.False(v.Validate(cmd).IsValid);
    }
}
