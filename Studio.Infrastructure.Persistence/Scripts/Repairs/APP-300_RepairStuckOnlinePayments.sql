/*
  APP-300 repair — online payments the gateway verified but that never reached the ledger.

  Cause: OnlinePaymentSetResultCommandHandler dereferenced OnlinePayment.ShortUrl, which is NULL for payments started
  from the customer panel (CustomerCreateOnlinePayment). It crashed AFTER saving VerifiedSuccess = 1, so no
  Transaction row was written and every retry answered "already paid".

  Encoding: the file is UTF-8 (Persian text). Run it in SSMS, or with sqlcmd add `-f 65001` — without it sqlcmd reads
  the file in the OEM code page and stores a garbled description suffix.

  Usage (run manually, per environment):
    1. Run as-is (@Apply = 0): lists the affected payments. Review them against the gateway panel
       (VerifiedRefId = gateway reference) before crediting anything.
    2. Set @Apply = 1 and run again: inserts one ledger row per listed payment, exactly as the fixed handler would,
       in one transaction. Re-running is safe: payments that already have a ledger row are skipped.

  Notes:
    - A payment whose ledger row was deleted by staff (Deleted = 1) is NOT recreated.
    - No SMS is sent for repaired rows (the handler's CreateTransactionEvent does not run).
    - Date uses SQL Server FORMAT(..., 'fa-IR'), which yields the same Persian-calendar yyyy/MM/dd as ToShamsi().
*/
SET QUOTED_IDENTIFIER ON; -- required for inserts into base.[Transaction] (filtered unique index, APP-301); sqlcmd defaults to OFF
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Apply bit = 0;
DECLARE @PayRegardCustomerPay tinyint = 0;      -- PayRegards.CustomerPay
DECLARE @PayRegardScheduleDeposit tinyint = 3;  -- PayRegards.ScheduleDeposit
DECLARE @ShortUrlTypeScheduleDeposit tinyint = 3; -- ShortUrlTypes.ScheduleDeposit

;WITH Stuck AS (
    SELECT op.Id, op.Guid, f.TenantId, op.FamilyId, f.Title AS FamilyTitle, op.Price, op.PriceUnit,
           op.VerifiedTime, op.VerifiedRefId, op.ShortUrlId, su.ShortUrlType, su.TypeEntityId
    FROM base.OnlinePayment AS op
    INNER JOIN base.Family AS f ON f.Id = op.FamilyId
    LEFT JOIN base.ShortUrl AS su ON su.Id = op.ShortUrlId
    WHERE op.VerifiedSuccess = 1
      AND NOT EXISTS (SELECT 1 FROM base.[Transaction] AS t WHERE t.OnlinePaymentId = op.Id)
)
SELECT Id AS OnlinePaymentId, Guid, TenantId, FamilyId, FamilyTitle, Price, PriceUnit, VerifiedTime, VerifiedRefId,
       CASE WHEN ShortUrlId IS NULL THEN 'customer panel' ELSE 'short link' END AS StartedFrom
FROM Stuck
ORDER BY TenantId, VerifiedTime;

IF @Apply = 1
BEGIN
    BEGIN TRANSACTION;

    INSERT INTO base.[Transaction]
        (TenantId, CreatedById, FamilyId, InvoiceId, ProjectId, [Date], MiladiDate, TrackingCode, [Description],
         BedPrice, BesPrice, PriceUnit, ScheduleId, OnlinePaymentId, PayRegard)
    OUTPUT inserted.Id AS TransactionId, inserted.OnlinePaymentId, inserted.TenantId, inserted.FamilyId, inserted.BesPrice
    SELECT f.TenantId, op.CreatedById, op.FamilyId, op.InvoiceId, op.ProjectId,
           FORMAT(op.VerifiedTime, 'yyyy/MM/dd', 'fa-IR'), op.VerifiedTime, op.VerifiedRefId,
           CONCAT(op.[Description], N' (ثبت اصلاحی APP-300)'),
           0, op.Price, op.PriceUnit,
           CASE WHEN su.ShortUrlType = @ShortUrlTypeScheduleDeposit THEN su.TypeEntityId END,
           op.Id,
           CASE WHEN su.ShortUrlType = @ShortUrlTypeScheduleDeposit THEN @PayRegardScheduleDeposit ELSE @PayRegardCustomerPay END
    FROM base.OnlinePayment AS op
    INNER JOIN base.Family AS f ON f.Id = op.FamilyId
    LEFT JOIN base.ShortUrl AS su ON su.Id = op.ShortUrlId
    WHERE op.VerifiedSuccess = 1
      AND op.VerifiedTime IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM base.[Transaction] AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.OnlinePaymentId = op.Id);

    COMMIT TRANSACTION;
END
