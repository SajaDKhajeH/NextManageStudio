using Studio.Application.Features.Finance.Commands;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Payments;

/// <summary>
/// Finance V3: per invoice / project / customer status. The invariant checked everywhere: the new per-entity view never
/// changes the customer's total — ProjectsDebt − PrepaymentAndCredit == Σ(BedPrice − BesPrice).
/// </summary>
public class FamilyLedgerTests
{
    private const long F = 1;

    private sealed class Data
    {
        public List<LedgerRow> Rows { get; } = new();
        public List<LedgerInvoiceInfo> Invoices { get; } = new();
        public List<LedgerAllocationRow> Allocations { get; } = new();
        public List<LedgerProjectInfo> Projects { get; } = new();
        private long _id = 100;
        private int _day = 1;

        public long Project(long id) { Projects.Add(new LedgerProjectInfo { Id = id, FamilyId = F, Code = "P" + id }); return id; }

        public long Invoice(decimal price, long? projectId, decimal discount = 0)
        {
            var id = ++_id;
            var date = $"1405/01/{_day++:00}";
            Invoices.Add(new LedgerInvoiceInfo { Id = id, FamilyId = F, Number = (int)id, Date = date, ProjectId = projectId });
            Rows.Add(new LedgerRow { Id = ++_id, FamilyId = F, InvoiceId = id, PayRegard = PayRegards.InvoicePrice, Bed = price, Date = date, MiladiDate = new DateTime(2026, 1, _day) });
            if (discount > 0)
                Rows.Add(new LedgerRow { Id = ++_id, FamilyId = F, InvoiceId = id, PayRegard = PayRegards.InvoiceDiscount, Bes = discount, Date = date });
            return id;
        }

        public long Pay(decimal amount, long? projectId = null, long? invoiceId = null, PayRegards regard = PayRegards.CustomerPay, bool toCredit = false)
        {
            var id = ++_id;
            Rows.Add(new LedgerRow
            {
                Id = id, FamilyId = F, ProjectId = projectId, InvoiceId = invoiceId, PayRegard = regard, Bes = amount,
                RemainderToCredit = toCredit, Date = $"1405/02/{_day:00}", MiladiDate = new DateTime(2026, 2, _day++)
            });
            return id;
        }

        public void Alloc(long paymentId, long invoiceId, decimal amount)
            => Allocations.Add(new LedgerAllocationRow { Id = ++_id, FamilyId = F, PaymentId = paymentId, InvoiceId = invoiceId, Amount = amount });

        public FamilyLedger Build() => new(F, Rows, Invoices, Allocations, Projects);
    }

    private static void AssertInvariant(FamilyLedger l) => Assert.Equal(l.Net, l.NetStatus);

    private static FamilyLedger Apply(FamilyLedger l, ReceiptPlan plan, Data d, decimal amount, long? projectId = null, long? invoiceId = null)
    {
        var id = d.Pay(amount, projectId, invoiceId, toCredit: plan.RemainderToCredit);
        foreach (var a in plan.Allocations)
            d.Alloc(id, a.InvoiceId, a.Amount);
        return d.Build();
    }

    [Fact]
    public void Invoice_balance_is_price_minus_discount_minus_allocations()
    {
        var d = new Data();
        var p = d.Project(1);
        var inv = d.Invoice(1000, p, discount: 100);
        var pay = d.Pay(400, p);
        d.Alloc(pay, inv, 400);
        var l = d.Build();

        Assert.Equal(900, l.Invoice(inv).Payable);
        Assert.Equal(500, l.Invoice(inv).Balance);
        Assert.Equal(500, l.ProjectBalance(p));
        Assert.Equal(500, l.Net);
        AssertInvariant(l);
    }

    [Fact]
    public void Invoice_mode_pays_the_invoice_then_the_projects_older_invoices_and_the_rest_is_free_credit()
    {
        var d = new Data();
        var p = d.Project(1);
        var older = d.Invoice(300, p);
        var target = d.Invoice(500, p);
        var l = d.Build();

        var plan = l.PlanReceipt(1000, PayRegards.CustomerPay, p, target,
            new PaymentAllocationRequest { Mode = "invoice", ExcessTarget = "credit" }, strict: true);

        Assert.False(plan.Failed);
        Assert.Equal([new PlannedAllocation(0, target, 500), new PlannedAllocation(0, older, 300)], plan.Allocations);
        Assert.True(plan.RemainderToCredit);

        l = Apply(l, plan, d, 1000, p, target);
        Assert.Equal(200, l.FreeCredit);
        Assert.Equal(0, l.ProjectBalance(p));
        AssertInvariant(l);
    }

    [Fact]
    public void An_excess_without_a_target_is_refused_when_another_project_owes()
    {
        var d = new Data();
        var p1 = d.Project(1);
        var p2 = d.Project(2);
        d.Invoice(100, p1);
        d.Invoice(500, p2);
        var l = d.Build();

        var strict = l.PlanReceipt(300, PayRegards.CustomerPay, p1, null, new PaymentAllocationRequest { Mode = "project" }, strict: true);
        Assert.True(strict.Failed);
        Assert.Equal(FamilyLedger.ExcessNeedsTargetMessage, strict.Error);

        // The gateway confirm is never refused: the excess becomes free credit.
        var lenient = l.PlanReceipt(300, PayRegards.CustomerPay, p1, null, new PaymentAllocationRequest { Mode = "project" }, strict: false);
        Assert.False(lenient.Failed);
        Assert.True(lenient.RemainderToCredit);
        Assert.Equal(100, lenient.Allocations.Sum(a => a.Amount));
    }

    [Fact]
    public void An_excess_sent_to_another_project_pays_its_oldest_invoices_and_the_rest_is_free_credit()
    {
        var d = new Data();
        var p1 = d.Project(1);
        var p2 = d.Project(2);
        var i1 = d.Invoice(100, p1);
        var i2a = d.Invoice(150, p2);
        var i2b = d.Invoice(150, p2);
        var l = d.Build();

        var plan = l.PlanReceipt(500, PayRegards.CustomerPay, p1, null,
            new PaymentAllocationRequest { Mode = "project", ExcessTarget = "project", ExcessProjectId = p2 }, strict: true);

        Assert.False(plan.Failed);
        Assert.Equal([new PlannedAllocation(0, i1, 100), new PlannedAllocation(0, i2a, 150), new PlannedAllocation(0, i2b, 150)], plan.Allocations);
        Assert.True(plan.RemainderToCredit);
        l = Apply(l, plan, d, 500, p1);
        Assert.Equal(100, l.FreeCredit);
        AssertInvariant(l);
    }

    [Fact]
    public void An_excess_target_project_of_another_customer_is_refused()
    {
        var d = new Data();
        var p1 = d.Project(1);
        d.Invoice(100, p1);
        var l = d.Build();

        var plan = l.PlanReceipt(300, PayRegards.CustomerPay, p1, null,
            new PaymentAllocationRequest { Mode = "project", ExcessTarget = "project", ExcessProjectId = 999 }, strict: true);
        Assert.True(plan.Failed);
    }

    [Fact]
    public void A_project_without_unpaid_invoices_keeps_the_whole_payment_as_its_prepayment()
    {
        var d = new Data();
        var p = d.Project(1);
        var l = d.Build();

        var plan = l.PlanReceipt(700, PayRegards.CustomerPay, p, null, new PaymentAllocationRequest { Mode = "project" }, strict: true);
        Assert.False(plan.Failed);
        Assert.Empty(plan.Allocations);
        Assert.False(plan.RemainderToCredit);

        l = Apply(l, plan, d, 700, p);
        Assert.Equal(-700, l.ProjectBalance(p));
        Assert.Equal(0, l.FreeCredit);
        Assert.Equal(700, l.PrepaymentAndCredit);
        AssertInvariant(l);
    }

    [Fact]
    public void A_deposit_is_never_split()
    {
        var d = new Data();
        var p = d.Project(1);
        d.Invoice(500, p);
        var l = d.Build();

        var plan = l.PlanReceipt(200, PayRegards.ScheduleDeposit, p, null, null, strict: false);
        Assert.Empty(plan.Allocations);
        Assert.False(plan.RemainderToCredit);
    }

    [Fact]
    public void Without_an_allocation_a_payment_settles_the_customers_debts_oldest_first()
    {
        var d = new Data();
        var p1 = d.Project(1);
        var p2 = d.Project(2);
        var a = d.Invoice(100, p2);
        var b = d.Invoice(100, p1);
        var c = d.Invoice(100, p2);
        var l = d.Build();

        // Project 1 first (its own invoice), then the rest of the customer's invoices by date.
        var plan = l.PlanReceipt(250, PayRegards.CustomerPay, p1, null, null, strict: false);
        Assert.Equal([new PlannedAllocation(0, b, 100), new PlannedAllocation(0, a, 100), new PlannedAllocation(0, c, 50)], plan.Allocations);
    }

    [Fact]
    public void Apply_credit_uses_free_credit_oldest_first_and_is_capped()
    {
        var d = new Data();
        var p = d.Project(1);
        var inv = d.Invoice(500, p);
        var c1 = d.Pay(100);
        var c2 = d.Pay(300);
        var l = d.Build();
        Assert.Equal(400, l.FreeCredit);
        Assert.Equal(500, l.ProjectBalance(p)); // the project still owes its whole invoice until credit is applied
        Assert.Equal(100, l.Net);                // the customer's net: 500 debt − 400 free credit
        AssertInvariant(l);

        Assert.False(l.PlanApplyCredit(450, p, null).Success); // above free credit
        var ok = l.PlanApplyCredit(350, p, null);
        Assert.True(ok.Success);
        Assert.Equal([new PlannedAllocation(c1, inv, 100), new PlannedAllocation(c2, inv, 250)], ok.Data);
    }

    [Fact]
    public void Refund_draws_from_free_credit_only()
    {
        var d = new Data();
        var p = d.Project(1);
        d.Pay(500, p); // prepayment of the project, not free credit
        var free = d.Pay(200);
        var l = d.Build();

        Assert.Equal(200, l.UsableFreeCredit);
        Assert.False(l.PlanRefund(300).Success);
        var ok = l.PlanRefund(150);
        Assert.Equal([(free, 150m)], ok.Data);
    }

    [Fact]
    public void A_refund_keeps_the_invariant()
    {
        var d = new Data();
        var pay = d.Pay(200);
        var refund = 500L;
        d.Rows.Add(new LedgerRow { Id = refund, FamilyId = F, PayRegard = PayRegards.CreditRefund, Bed = 150, Date = "1405/03/01" });
        d.Allocations.Add(new LedgerAllocationRow { Id = 900, FamilyId = F, PaymentId = pay, RefundId = refund, Amount = 150 });
        var l = d.Build();

        Assert.Equal(50, l.FreeCredit);
        Assert.Equal(-50, l.Net);
        AssertInvariant(l);
    }

    [Fact]
    public void Reducing_an_invoice_moves_the_surplus_to_the_projects_oldest_unpaid_invoice_then_to_free_credit()
    {
        var d = new Data();
        var p = d.Project(1);
        var edited = d.Invoice(1000, p);
        var other = d.Invoice(200, p);
        var pay = d.Pay(1000, p);
        d.Alloc(pay, edited, 1000);
        var l = d.Build();

        var plan = l.PlanRelease(edited, 600);
        Assert.Equal(400, plan.Surplus);
        Assert.Equal(400, plan.Reductions.Sum(r => r.Amount));
        Assert.Equal([new PlannedAllocation(pay, other, 200)], plan.Moves);
        Assert.Contains(pay, plan.ToCredit);
    }

    [Fact]
    public void Credits_on_a_new_invoice_are_capped_and_another_projects_prepayment_is_refused()
    {
        var d = new Data();
        var p1 = d.Project(1);
        var p2 = d.Project(2);
        var prepay1 = d.Pay(300, p1);
        var prepay2 = d.Pay(300, p2);
        var free = d.Pay(500);
        var l = d.Build();

        var ok = l.PlanInvoiceCredits(p1, 600, [(prepay1, 300m), (free, 500m)]);
        Assert.True(ok.Success);
        Assert.Equal([(prepay1, 300m), (free, 300m)], ok.Data);

        Assert.False(l.PlanInvoiceCredits(p1, 600, [(prepay2, 300m)]).Success);
        Assert.False(l.PlanInvoiceCredits(p1, 600, [(12345L, 10m)]).Success);
    }

    [Fact]
    public void A_voided_pair_has_no_effect()
    {
        var d = new Data();
        var p = d.Project(1);
        d.Invoice(500, p);
        var pay = d.Pay(500, p);
        d.Rows.Single(r => r.Id == pay).IsVoided = true;
        d.Rows.Add(new LedgerRow { Id = 7000, FamilyId = F, PayRegard = PayRegards.CustomerPay, Bes = -500, IsVoided = true, VoidOfId = pay, ProjectId = p });
        var l = d.Build();

        Assert.Null(l.Payment(pay));
        Assert.Equal(500, l.ProjectBalance(p));
        Assert.Equal(500, l.Net);
        AssertInvariant(l);
    }

    [Fact]
    public void Legacy_rows_outside_invoices_count_as_debt_and_limit_usable_credit()
    {
        var d = new Data();
        d.Pay(300);
        d.Rows.Add(new LedgerRow { Id = 8000, FamilyId = F, PayRegard = PayRegards.CustomerPay, Bes = -100 }); // unpaired negative receipt
        var l = d.Build();

        Assert.Equal(200, l.FreeCredit);
        Assert.Equal(200, l.UsableFreeCredit);
        Assert.Equal(200, l.UsableFreeSources().Sum(x => x.Usable));
        AssertInvariant(l);

        d.Rows.Add(new LedgerRow { Id = 8001, FamilyId = F, PayRegard = PayRegards.CustomerPay, Bes = -500 });
        l = d.Build();
        Assert.Equal(0, l.FreeCredit);
        Assert.Equal(300, l.OtherDebt);
        Assert.Equal(0, l.UsableFreeCredit);
        AssertInvariant(l);
    }

    [Fact]
    public void A_batch_of_receipts_sees_what_the_previous_ones_paid()
    {
        var d = new Data();
        var p = d.Project(1);
        var inv = d.Invoice(100, p);
        var l = d.Build();
        var alloc = new PaymentAllocationRequest { Mode = "project", ExcessTarget = "credit" };

        var first = l.PlanReceipt(80, PayRegards.CustomerPay, p, null, alloc, strict: false, paymentKey: -1);
        var k1 = l.RegisterNewReceipt(new LedgerRow { ProjectId = p, PayRegard = PayRegards.CustomerPay, Bes = 80 });
        foreach (var a in first.Allocations) l.RegisterAllocation(k1, a.InvoiceId, a.Amount);

        var second = l.PlanReceipt(80, PayRegards.CustomerPay, p, null, alloc, strict: false);
        Assert.Equal([new PlannedAllocation(0, inv, 20)], second.Allocations);
        Assert.True(second.RemainderToCredit);
    }

    [Theory]
    [InlineData("project")]
    [InlineData("credit")]
    public void A_batch_applies_the_excess_target_to_its_total(string excessTarget)
    {
        var d = new Data();
        var a = d.Project(1);
        var b = d.Project(2);
        var invoiceA = d.Invoice(100, a);
        var invoiceB = d.Invoice(200, b);
        var l = d.Build();
        var alloc = new PaymentAllocationRequest { Mode = "project", ExcessTarget = excessTarget, ExcessProjectId = b };

        var plans = l.PlanReceiptBatch([100m, 100m, 100m], PayRegards.CustomerPay, a, null, alloc, strict: true);

        Assert.All(plans, p => Assert.False(p.Failed));
        Assert.All(plans, p => Assert.True(p.RemainderToCredit));
        Assert.Equal([new PlannedAllocation(0, invoiceA, 100)], plans[0].Allocations);
        var toB = excessTarget == "project" ? new[] { new PlannedAllocation(0, invoiceB, 100) } : [];
        Assert.Equal(toB, plans[1].Allocations);
        Assert.Equal(toB, plans[2].Allocations);
    }

    [Fact]
    public void A_batch_splits_an_allocation_across_receipts()
    {
        var d = new Data();
        var p = d.Project(1);
        var first = d.Invoice(150, p);
        var second = d.Invoice(100, p);
        var l = d.Build();

        var plans = l.PlanReceiptBatch([100m, 100m, 100m], PayRegards.CustomerPay, p, null, null, strict: false);

        Assert.Equal([new PlannedAllocation(0, first, 100)], plans[0].Allocations);
        Assert.Equal([new PlannedAllocation(0, first, 50), new PlannedAllocation(0, second, 50)], plans[1].Allocations);
        Assert.Equal([new PlannedAllocation(0, second, 50)], plans[2].Allocations);
        Assert.All(plans, x => Assert.False(x.RemainderToCredit));
    }

    [Fact]
    public void The_same_prepayment_picked_twice_is_not_spent_twice()
    {
        var d = new Data();
        var p = d.Project(1);
        var prepay = d.Pay(1000, p);
        var l = d.Build();

        var plan = l.PlanInvoiceCredits(p, 2000, [(prepay, 1000m), (prepay, 1000m)]);

        Assert.Equal(1000, plan.Data.Sum(x => x.Amount));
    }

    [Fact]
    public void Void_rules()
    {
        Assert.True(VoidRules.Check(PayRegards.CustomerPay, false, false, false, 0, 100).Success);
        Assert.True(VoidRules.Check(PayRegards.CreditRefund, false, false, false, 100, 0).Success);
        Assert.False(VoidRules.Check(PayRegards.CustomerPay, true, false, false, 0, 100).Success);
        Assert.False(VoidRules.Check(PayRegards.CustomerPay, false, true, false, 0, -100).Success);
        Assert.False(VoidRules.Check(PayRegards.InvoicePrice, false, false, false, 100, 0).Success);
        Assert.False(VoidRules.Check(PayRegards.CustomerPay, false, false, true, 0, 100).Success);
    }

    [Fact]
    public void BuildVoid_marks_the_row_and_returns_an_opposite_counter_entry()
    {
        var pay = new Transaction { Id = 5, TenantId = 3, FamilyId = 9, BesPrice = 250, PayRegard = PayRegards.ScheduleDeposit, ScheduleId = 4 };
        var counter = pay.BuildVoid("ثبت تکراری", 1, new DateTime(2026, 12, 9), "1405/09/18", "ابطال");

        Assert.True(pay.IsVoided);
        Assert.True(counter.IsVoided);
        Assert.Same(pay, counter.VoidOf);
        Assert.Equal(-250, counter.BesPrice);
        Assert.Equal(4, counter.ScheduleId); // the deposit sum of the appointment nets to zero
        Assert.False(pay.IsAllocatableReceipt);
    }
}
