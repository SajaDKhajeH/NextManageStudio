using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text.Json;
using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.Application.Features.CustomerBalances;

public abstract class DebtSmsRequest
{
    public List<long> FamilyIds { get; set; }
    public string Template { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
}

#region Preview

/// <summary><c>POST /CustomerBalance/PreviewDebtSms</c>: nothing is sent; the preview is pinned for a later send.</summary>
public class PreviewDebtSmsCommand : DebtSmsRequest, IRequest<Result<DebtSmsPreviewDto>>
{
}

public class PreviewDebtSmsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser)
    : IRequestHandler<PreviewDebtSmsCommand, Result<DebtSmsPreviewDto>>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private static Result<DebtSmsPreviewDto> Reject(string message, ErrorType type = ErrorType.Validation)
    {
        var r = Result<DebtSmsPreviewDto>.Failed(type, message);
        r.NoSideEffects = true;
        return r;
    }

    public async Task<Result<DebtSmsPreviewDto>> Handle(PreviewDebtSmsCommand request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Reject(CustomerBalanceAccess.ForbiddenMessage, ErrorType.Forbidden);
        var ids = (request.FamilyIds ?? []).Distinct().ToList();
        if (ids.Count == 0 || ids.Count > CustomerBalanceRules.MaxSelection || ids.Any(x => x <= 0))
            return Reject($"بین ۱ تا {CustomerBalanceRules.MaxSelection} مشتری انتخاب کنید");
        if (!request.SendToFather && !request.SendToMother)
            return Reject("گیرنده‌ی پیامک را انتخاب کنید (آقا و/یا خانم)");
        var template = request.Template?.Trim();
        var valid = DebtSmsTemplate.Validate(template);
        if (!valid.Success)
            return Reject(valid.Message);

        var tenantId = tenantService.CurrentTenant.TenantId;
        var plan = await DebtSmsPlanner.PlanAsync(uow, tenantId, ids, template, request.SendToFather, request.SendToMother, ct);
        if (plan.Jobs.Count == 0 && plan.Issues.Count == 0)
            return Reject("هیچ مشتری بدهکاری در انتخاب شما نیست");

        var token = Base64Url(RandomNumberGenerator.GetBytes(32));
        var snapshot = new DebtSmsSnapshot
        {
            ActorId = currentUser.UserId,
            FamilyIds = ids.Order().ToList(),
            Template = template,
            SendToFather = request.SendToFather,
            SendToMother = request.SendToMother,
            Signature = plan.Signature,
            RecipientCount = plan.Jobs.Count,
            SkippedCustomerCount = ids.Count - plan.EligibleCustomerCount
        };
        uow.CustomerBalanceOperations.Add(new CustomerBalanceOperation
        {
            TenantId = tenantId,
            Kind = CustomerBalanceOperationKinds.DebtSmsPreview,
            Key = token,
            PayloadHash = CustomerBalanceRules.Hash(token),
            PayloadJson = JsonSerializer.Serialize(snapshot, DebtSmsJson.Options),
            ExpiresAt = DateTime.UtcNow.Add(Lifetime)
        });
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved.Failed<DebtSmsPreviewDto>();

        return Result<DebtSmsPreviewDto>.Ok(new DebtSmsPreviewDto
        {
            PreviewToken = token,
            EligibleCustomerCount = plan.EligibleCustomerCount,
            RecipientCount = plan.Jobs.Count,
            SkippedCustomerCount = snapshot.SkippedCustomerCount,
            IssueCount = plan.Issues.Count,
            Issues = plan.Issues.Take(100).ToList(),
            Samples = plan.Jobs.DistinctBy(j => j.FamilyId).Take(3)
                .Select(j => new DebtSmsSampleDto { CustomerName = j.CustomerName, Text = j.Text }).ToList()
        });
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

#endregion

#region Send

/// <summary><c>POST /CustomerBalance/SendDebtSms</c>: sends exactly what the preview showed, once per token.</summary>
public class SendDebtSmsCommand : IRequest<Result<DebtSmsSendResultDto>>
{
    public string PreviewToken { get; set; }
}

/// <summary>
/// Same delivery path as the existing bulk SMS (<c>SendNotificationService</c>): the <see cref="NotificationEntity"/>
/// rows are committed together with the idempotency record, then handed to the SMS provider; a failed delivery keeps its
/// row marked failed so the existing retry tool applies. A changed amount, recipient or text rejects the whole preview.
/// </summary>
public class SendDebtSmsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser,
    ISmsSender smsSender, ILogger<SendDebtSmsCommandHandler> logger)
    : IRequestHandler<SendDebtSmsCommand, Result<DebtSmsSendResultDto>>
{
    private static Result<DebtSmsSendResultDto> Reject(string message, ErrorType type = ErrorType.Conflict)
    {
        var r = Result<DebtSmsSendResultDto>.Failed(type, message);
        r.NoSideEffects = true;
        return r;
    }

    public async Task<Result<DebtSmsSendResultDto>> Handle(SendDebtSmsCommand request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Reject(CustomerBalanceAccess.ForbiddenMessage, ErrorType.Forbidden);
        var token = request.PreviewToken?.Trim();
        if (string.IsNullOrEmpty(token) || token.Length > 100)
            return Reject("پیش‌نمایش نامعتبر است؛ دوباره پیش‌نمایش بگیرید", ErrorType.Validation);

        var tenantId = tenantService.CurrentTenant.TenantId;
        var actorId = currentUser.UserId;
        List<NotificationEntity> notifications = [];
        long operationId = 0;
        DebtSmsSendResultDto data = null;

        var committed = await uow.ExecuteInTransactionAsync(async tct =>
        {
            // One send at a time per tenant: the replay check and the insert below cannot interleave.
            await uow.AcquireExclusiveLockAsync($"CustomerBalance:DebtSms:{tenantId}", tct);

            var done = await uow.CustomerBalanceOperations.AsNoTracking()
                .Where(x => x.Kind == CustomerBalanceOperationKinds.DebtSmsSend && x.Key == token)
                .Select(x => new { x.ResultJson, x.CreatedById }).SingleOrDefaultAsync(tct);
            if (done != null)
            {
                if (done.CreatedById != actorId)
                    return Reject("پیش‌نمایش نامعتبر است؛ دوباره پیش‌نمایش بگیرید", ErrorType.Forbidden);
                return Result<DebtSmsSendResultDto>.Ok(JsonSerializer.Deserialize<DebtSmsSendResultDto>(done.ResultJson, DebtSmsJson.Options));
            }

            var preview = await uow.CustomerBalanceOperations.AsNoTracking()
                .Where(x => x.Kind == CustomerBalanceOperationKinds.DebtSmsPreview && x.Key == token)
                .Select(x => new { x.PayloadJson, x.ExpiresAt }).SingleOrDefaultAsync(tct);
            var snapshot = preview == null ? null : JsonSerializer.Deserialize<DebtSmsSnapshot>(preview.PayloadJson, DebtSmsJson.Options);
            if (snapshot == null || snapshot.ActorId != actorId)
                return Reject("پیش‌نمایش پیدا نشد؛ دوباره پیش‌نمایش بگیرید", ErrorType.NotFound);
            if (preview.ExpiresAt < DateTime.UtcNow)
                return Reject("پیش‌نمایش منقضی شده است؛ دوباره پیش‌نمایش بگیرید");

            var plan = await DebtSmsPlanner.PlanAsync(uow, tenantId, snapshot.FamilyIds, snapshot.Template,
                snapshot.SendToFather, snapshot.SendToMother, tct);
            if (plan.Jobs.Count == 0)
                return Reject("گیرنده‌ی قابل ارسالی وجود ندارد");
            if (plan.Signature != snapshot.Signature || plan.Jobs.Count != snapshot.RecipientCount)
                return Reject("مبلغ بدهی، گیرنده‌ها یا متن پیام از زمان پیش‌نمایش تغییر کرده است؛ دوباره پیش‌نمایش بگیرید");

            foreach (var job in plan.Jobs)
            {
                var n = NotificationEntity.Full(tenantId, job.Mobile, job.Text, job.PersonId, null, actorId, null, null, null, null);
                uow.Notifications.Add(n);
                notifications.Add(n);
            }
            data = new DebtSmsSendResultDto
            {
                BatchId = $"DS-{DateTime.Now:yyyyMMdd}-{CustomerBalanceRules.Hash(token)[..8].ToUpperInvariant()}",
                QueuedCount = plan.Jobs.Count,
                FailedCount = 0,
                SkippedCount = 0
            };
            var op = new CustomerBalanceOperation
            {
                TenantId = tenantId,
                Kind = CustomerBalanceOperationKinds.DebtSmsSend,
                Key = token,
                PayloadHash = CustomerBalanceRules.Hash(snapshot.Signature),
                ResultJson = JsonSerializer.Serialize(data, DebtSmsJson.Options)
            };
            uow.CustomerBalanceOperations.Add(op);
            var saved = await uow.SaveChangesAsync(tct);
            if (!saved.Success)
                return saved.Failed<DebtSmsSendResultDto>();
            operationId = op.Id;
            return Result<DebtSmsSendResultDto>.Ok(data);
        }, ct);

        if (!committed.Success || notifications.Count == 0)
            return committed; // a rejection, or an identical retry answered from the stored result

        // Delivery after the commit; it finishes even if the caller gives up (the result is already recorded).
        var failed = 0;
        foreach (var n in notifications)
        {
            try
            {
                var sent = await smsSender.SendSmsAsync(tenantId, n.Mobile, n.Text, CancellationToken.None);
                if (sent.Success)
                    n.SetSuccess(sent.Data.MessageId, sent.Data.Cost);
                else
                {
                    n.SetFailed(sent.Message);
                    failed++;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Debt SMS delivery failed for notification {NotificationId}", n.Id);
                n.SetFailed("خطا در ارتباط با سرویس پیامک");
                failed++;
            }
        }
        data.QueuedCount = notifications.Count - failed;
        data.FailedCount = failed;
        var op2 = await uow.CustomerBalanceOperations.SingleAsync(x => x.Id == operationId, CancellationToken.None);
        op2.ResultJson = JsonSerializer.Serialize(data, DebtSmsJson.Options);
        var final = await uow.SaveChangesAsync(CancellationToken.None);
        if (!final.Success)
            logger.LogWarning("Debt SMS batch {BatchId}: delivery status could not be saved", data.BatchId);
        return Result<DebtSmsSendResultDto>.Ok(data);
    }
}

#endregion
