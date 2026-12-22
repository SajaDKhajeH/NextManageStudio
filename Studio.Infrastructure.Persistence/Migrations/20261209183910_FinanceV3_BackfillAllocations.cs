using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Finance V3 data backfill (no schema change). Before this release payments were not linked to invoices: only the
    /// customer's total (Σ BedPrice − BesPrice) existed. This migration gives the existing data per-invoice balances without
    /// changing any customer's total:
    /// <list type="number">
    /// <item>Cancelled pairs: a bounced/returned cheque's payment and its reversal (linked on the cheque), then any other
    /// negative receipt paired with the matching receipt (same customer, purpose, tracking code, amount, invoice, project,
    /// appointment; n-th with n-th), are marked voided and linked (<c>VoidOfTransactionId</c>) — they net to zero.</item>
    /// <item>Allocation, oldest first (decided with the product owner): (1) a payment registered for an invoice pays that
    /// invoice; (2) a payment registered for a project pays that project's invoices; (3) what is left of every payment
    /// pays the customer's remaining invoices. Leftover stays a project prepayment (payment with a project) or free credit.</item>
    /// </list>
    /// Set-based (running sums + interval overlap), explicit tenant/deleted predicates (no EF query filters here),
    /// idempotent (does nothing once backfill rows exist; skips payments that already have allocations).
    /// Verification query (Σ ledger = invoices − allocations − remainders per family): see FINANCE-V3 notes in TaskList.md.
    /// </summary>
    public partial class FinanceV3_BackfillAllocations : Migration
    {
        /// <summary>Reason written on pairs voided by this migration; Down resets exactly these rows.</summary>
        internal const string Marker = "برگشت/اصلاح پیش از وضعیت مالی جدید";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM [base].[PaymentAllocation] WHERE [Kind] = 3) RETURN;
DECLARE @marker nvarchar(500) = N'{Marker}';

-- ── 0a. Cheque payment + its reversal (linked on the cheque) ────────────────────────────────────────────────────────
SELECT o.[Id] AS PosId, r.[Id] AS NegId
INTO #pairs
FROM [base].[Cheque] c
JOIN [base].[Transaction] o ON o.[Id] = c.[PaymentTransactionId] AND o.[TenantId] = c.[TenantId] AND o.[Deleted] = 0
JOIN [base].[Transaction] r ON r.[Id] = c.[ReversalTransactionId] AND r.[TenantId] = c.[TenantId] AND r.[Deleted] = 0
WHERE o.[IsVoided] = 0 AND r.[IsVoided] = 0 AND r.[VoidOfTransactionId] IS NULL
  AND o.[BesPrice] > 0 AND r.[BesPrice] = -o.[BesPrice] AND r.[FamilyId] = o.[FamilyId]
  AND NOT EXISTS (SELECT 1 FROM [base].[Transaction] x WHERE x.[VoidOfTransactionId] = o.[Id]);

-- ── 0b. Other negative receipts paired with the matching receipt (n-th with n-th) ───────────────────────────────────
;WITH neg AS (
    SELECT t.[Id], t.[TenantId], t.[FamilyId], t.[PayRegard], ISNULL(t.[TrackingCode], N'') AS Tc, -t.[BesPrice] AS Amt,
           ISNULL(t.[InvoiceId], 0) AS Inv, ISNULL(t.[ProjectId], 0) AS Prj, ISNULL(t.[ScheduleId], 0) AS Sch,
           ROW_NUMBER() OVER (PARTITION BY t.[TenantId], t.[FamilyId], t.[PayRegard], ISNULL(t.[TrackingCode], N''), t.[BesPrice],
                                           ISNULL(t.[InvoiceId], 0), ISNULL(t.[ProjectId], 0), ISNULL(t.[ScheduleId], 0)
                              ORDER BY t.[MiladiDate], t.[Id]) AS Rn
    FROM [base].[Transaction] t
    WHERE t.[Deleted] = 0 AND t.[IsVoided] = 0 AND t.[VoidOfTransactionId] IS NULL AND t.[BesPrice] < 0 AND t.[BedPrice] = 0
      AND t.[PayRegard] IN (0, 3) AND t.[Id] NOT IN (SELECT NegId FROM #pairs)
), pos AS (
    SELECT t.[Id], t.[TenantId], t.[FamilyId], t.[PayRegard], ISNULL(t.[TrackingCode], N'') AS Tc, t.[BesPrice] AS Amt,
           ISNULL(t.[InvoiceId], 0) AS Inv, ISNULL(t.[ProjectId], 0) AS Prj, ISNULL(t.[ScheduleId], 0) AS Sch,
           ROW_NUMBER() OVER (PARTITION BY t.[TenantId], t.[FamilyId], t.[PayRegard], ISNULL(t.[TrackingCode], N''), t.[BesPrice],
                                           ISNULL(t.[InvoiceId], 0), ISNULL(t.[ProjectId], 0), ISNULL(t.[ScheduleId], 0)
                              ORDER BY t.[MiladiDate], t.[Id]) AS Rn
    FROM [base].[Transaction] t
    WHERE t.[Deleted] = 0 AND t.[IsVoided] = 0 AND t.[VoidOfTransactionId] IS NULL AND t.[BesPrice] > 0 AND t.[BedPrice] = 0
      AND t.[PayRegard] IN (0, 3) AND t.[Id] NOT IN (SELECT PosId FROM #pairs)
      AND NOT EXISTS (SELECT 1 FROM [base].[Transaction] x WHERE x.[VoidOfTransactionId] = t.[Id])
)
INSERT INTO #pairs (PosId, NegId)
SELECT p.[Id], n.[Id]
FROM neg n
JOIN pos p ON p.[TenantId] = n.[TenantId] AND p.[FamilyId] = n.[FamilyId] AND p.[PayRegard] = n.[PayRegard] AND p.Tc = n.Tc
          AND p.Amt = n.Amt AND p.Inv = n.Inv AND p.Prj = n.Prj AND p.Sch = n.Sch AND p.Rn = n.Rn;

UPDATE r SET r.[IsVoided] = 1, r.[VoidOfTransactionId] = pr.PosId, r.[VoidReason] = @marker, r.[VoidedTime] = r.[MiladiDate]
FROM [base].[Transaction] r JOIN #pairs pr ON pr.NegId = r.[Id];
UPDATE o SET o.[IsVoided] = 1, o.[VoidReason] = @marker, o.[VoidedTime] = r.[MiladiDate]
FROM [base].[Transaction] o JOIN #pairs pr ON pr.PosId = o.[Id] JOIN [base].[Transaction] r ON r.[Id] = pr.NegId;

-- ── 1. Receipts and open invoices ───────────────────────────────────────────────────────────────────────────────────
SELECT t.[Id], t.[TenantId], t.[FamilyId], t.[InvoiceId], t.[ProjectId], t.[MiladiDate], t.[CreatedById],
       CAST(t.[BesPrice] AS decimal(18, 0)) AS Rem
INTO #r
FROM [base].[Transaction] t
WHERE t.[Deleted] = 0 AND t.[IsVoided] = 0 AND t.[VoidOfTransactionId] IS NULL AND t.[BesPrice] > 0 AND t.[PayRegard] IN (0, 3)
  AND NOT EXISTS (SELECT 1 FROM [base].[PaymentAllocation] a WHERE a.[PaymentId] = t.[Id] AND a.[Deleted] = 0);

SELECT i.[Id], i.[TenantId], i.[FamilyId], i.[ProjectId], i.[Date] AS D,
       CAST(SUM(t.[BedPrice] - t.[BesPrice]) AS decimal(18, 0)) AS Rem
INTO #i
FROM [base].[Invoice] i
JOIN [base].[Transaction] t ON t.[InvoiceId] = i.[Id] AND t.[TenantId] = i.[TenantId] AND t.[FamilyId] = i.[FamilyId]
                           AND t.[Deleted] = 0 AND t.[PayRegard] IN (1, 2)
WHERE i.[Deleted] = 0
GROUP BY i.[Id], i.[TenantId], i.[FamilyId], i.[ProjectId], i.[Date];

UPDATE i SET i.Rem = i.Rem - a.S
FROM #i i JOIN (SELECT [InvoiceId], SUM([Amount]) AS S FROM [base].[PaymentAllocation]
                WHERE [Deleted] = 0 AND [InvoiceId] IS NOT NULL GROUP BY [InvoiceId]) a ON a.[InvoiceId] = i.[Id];
DELETE FROM #i WHERE Rem <= 0;

CREATE TABLE #p (PaymentId bigint NOT NULL, InvoiceId bigint NOT NULL, Amount decimal(18, 0) NOT NULL);
CREATE TABLE #a (PaymentId bigint NOT NULL, InvoiceId bigint NOT NULL, Amount decimal(18, 0) NOT NULL);

-- ── 2. Pass 1: payment registered for an invoice → that invoice ─────────────────────────────────────────────────────
;WITH rp AS (
    SELECT r.[Id], r.[InvoiceId], r.Rem,
           SUM(r.Rem) OVER (PARTITION BY r.[InvoiceId] ORDER BY r.[MiladiDate], r.[Id] ROWS UNBOUNDED PRECEDING) - r.Rem AS S
    FROM #r r JOIN #i i ON i.[Id] = r.[InvoiceId] AND i.[TenantId] = r.[TenantId] AND i.[FamilyId] = r.[FamilyId]
    WHERE r.Rem > 0
)
INSERT INTO #p (PaymentId, InvoiceId, Amount)
SELECT rp.[Id], i.[Id], (CASE WHEN rp.S + rp.Rem < i.Rem THEN rp.S + rp.Rem ELSE i.Rem END) - rp.S
FROM rp JOIN #i i ON i.[Id] = rp.[InvoiceId]
WHERE rp.S < i.Rem;

UPDATE r SET r.Rem = r.Rem - p.S FROM #r r JOIN (SELECT PaymentId, SUM(Amount) AS S FROM #p GROUP BY PaymentId) p ON p.PaymentId = r.[Id];
UPDATE i SET i.Rem = i.Rem - p.S FROM #i i JOIN (SELECT InvoiceId, SUM(Amount) AS S FROM #p GROUP BY InvoiceId) p ON p.InvoiceId = i.[Id];
INSERT INTO #a SELECT * FROM #p; TRUNCATE TABLE #p;

-- ── 3. Pass 2: payment registered for a project → that project's invoices, oldest first ─────────────────────────────
;WITH rp AS (
    SELECT r.[Id], r.[TenantId], r.[FamilyId], r.[ProjectId], r.Rem,
           SUM(r.Rem) OVER (PARTITION BY r.[TenantId], r.[FamilyId], r.[ProjectId] ORDER BY r.[MiladiDate], r.[Id] ROWS UNBOUNDED PRECEDING) - r.Rem AS S
    FROM #r r WHERE r.Rem > 0 AND r.[ProjectId] IS NOT NULL
), ip AS (
    SELECT i.[Id], i.[TenantId], i.[FamilyId], i.[ProjectId], i.Rem,
           SUM(i.Rem) OVER (PARTITION BY i.[TenantId], i.[FamilyId], i.[ProjectId] ORDER BY i.D, i.[Id] ROWS UNBOUNDED PRECEDING) - i.Rem AS S
    FROM #i i WHERE i.Rem > 0 AND i.[ProjectId] IS NOT NULL
)
INSERT INTO #p (PaymentId, InvoiceId, Amount)
SELECT rp.[Id], ip.[Id],
       (CASE WHEN rp.S + rp.Rem < ip.S + ip.Rem THEN rp.S + rp.Rem ELSE ip.S + ip.Rem END) - (CASE WHEN rp.S > ip.S THEN rp.S ELSE ip.S END)
FROM rp JOIN ip ON ip.[TenantId] = rp.[TenantId] AND ip.[FamilyId] = rp.[FamilyId] AND ip.[ProjectId] = rp.[ProjectId]
WHERE rp.S < ip.S + ip.Rem AND ip.S < rp.S + rp.Rem;

UPDATE r SET r.Rem = r.Rem - p.S FROM #r r JOIN (SELECT PaymentId, SUM(Amount) AS S FROM #p GROUP BY PaymentId) p ON p.PaymentId = r.[Id];
UPDATE i SET i.Rem = i.Rem - p.S FROM #i i JOIN (SELECT InvoiceId, SUM(Amount) AS S FROM #p GROUP BY InvoiceId) p ON p.InvoiceId = i.[Id];
INSERT INTO #a SELECT * FROM #p; TRUNCATE TABLE #p;

-- ── 4. Pass 3: what is left of every payment → the customer's remaining invoices, oldest first ─────────────────────
;WITH rp AS (
    SELECT r.[Id], r.[TenantId], r.[FamilyId], r.Rem,
           SUM(r.Rem) OVER (PARTITION BY r.[TenantId], r.[FamilyId] ORDER BY r.[MiladiDate], r.[Id] ROWS UNBOUNDED PRECEDING) - r.Rem AS S
    FROM #r r WHERE r.Rem > 0
), ip AS (
    SELECT i.[Id], i.[TenantId], i.[FamilyId], i.Rem,
           SUM(i.Rem) OVER (PARTITION BY i.[TenantId], i.[FamilyId] ORDER BY i.D, i.[Id] ROWS UNBOUNDED PRECEDING) - i.Rem AS S
    FROM #i i WHERE i.Rem > 0
)
INSERT INTO #p (PaymentId, InvoiceId, Amount)
SELECT rp.[Id], ip.[Id],
       (CASE WHEN rp.S + rp.Rem < ip.S + ip.Rem THEN rp.S + rp.Rem ELSE ip.S + ip.Rem END) - (CASE WHEN rp.S > ip.S THEN rp.S ELSE ip.S END)
FROM rp JOIN ip ON ip.[TenantId] = rp.[TenantId] AND ip.[FamilyId] = rp.[FamilyId]
WHERE rp.S < ip.S + ip.Rem AND ip.S < rp.S + rp.Rem;
INSERT INTO #a SELECT * FROM #p;

-- ── 5. Write ────────────────────────────────────────────────────────────────────────────────────────────────────────
INSERT INTO [base].[PaymentAllocation] ([PaymentId], [InvoiceId], [RefundTransactionId], [Amount], [Kind],
                                         [CreationTime], [CreatedById], [TenantId], [Deleted])
SELECT a.PaymentId, a.InvoiceId, NULL, SUM(a.Amount), 3, GETDATE(), r.[CreatedById], r.[TenantId], 0
FROM #a a JOIN #r r ON r.[Id] = a.PaymentId
GROUP BY a.PaymentId, a.InvoiceId, r.[CreatedById], r.[TenantId]
HAVING SUM(a.Amount) > 0;

DROP TABLE #a; DROP TABLE #p; DROP TABLE #i; DROP TABLE #r; DROP TABLE #pairs;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
DELETE FROM [base].[PaymentAllocation] WHERE [Kind] = 3;
UPDATE [base].[Transaction]
SET [IsVoided] = 0, [VoidOfTransactionId] = NULL, [VoidReason] = NULL, [VoidedTime] = NULL
WHERE [VoidReason] = N'{Marker}';
");
        }
    }
}
