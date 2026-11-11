/*
  APP-301 report — run BEFORE the TransactionOnlinePaymentUnique migration (it refuses to run while these exist).

  Section 1: online payments credited to the ledger more than once (concurrent gateway callbacks before APP-301).
             Keep ONE row per payment (normally the oldest, i.e. the lowest Id) and remove the extra credit(s) the way
             your accounting requires (staff delete in the Payments page, or a reviewed DELETE). Soft-deleted rows also
             count for the unique index: physically remove the extras, or clear their OnlinePaymentId.
  Section 2: ledger rows whose OnlinePaymentId points at a payment that no longer exists (blocks the new FK).

  Read-only: this script changes nothing. Run in SSMS or `sqlcmd -f 65001` (UTF-8).
*/
SET NOCOUNT ON;

-- Section 1: duplicate credits
;WITH Dups AS (
    SELECT OnlinePaymentId
    FROM base.[Transaction]
    WHERE OnlinePaymentId IS NOT NULL
    GROUP BY OnlinePaymentId
    HAVING COUNT(*) > 1
)
SELECT t.OnlinePaymentId, t.Id AS TransactionId, t.TenantId, t.FamilyId, f.Title AS FamilyTitle, t.BesPrice, t.[Date],
       t.MiladiDate, t.TrackingCode, t.Deleted, t.CreationTime,
       ROW_NUMBER() OVER (PARTITION BY t.OnlinePaymentId ORDER BY t.Id) AS CreditNo -- CreditNo > 1 = extra credit
FROM base.[Transaction] AS t
INNER JOIN Dups AS d ON d.OnlinePaymentId = t.OnlinePaymentId
LEFT JOIN base.Family AS f ON f.Id = t.FamilyId
ORDER BY t.TenantId, t.OnlinePaymentId, t.Id;

-- Section 2: ledger rows pointing at missing online payments
SELECT t.Id AS TransactionId, t.TenantId, t.FamilyId, t.OnlinePaymentId, t.BesPrice, t.[Date], t.Deleted
FROM base.[Transaction] AS t
WHERE t.OnlinePaymentId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM base.OnlinePayment AS op WHERE op.Id = t.OnlinePaymentId)
ORDER BY t.TenantId, t.Id;
