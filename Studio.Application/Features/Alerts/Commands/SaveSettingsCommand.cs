using System.Globalization;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Commands;

/// <summary>PUT /Alert/SaveSettings. Other server-side settings (quiet hours, SMS cap) are never touched by this call.</summary>
public sealed class SaveSettingsCommand : AlertSettingsDto, IRequest<Result<AlertSettingsDto>>;

public sealed class SaveSettingsCommandHandler(
    IStudioUnitOfWork uow, IAlertStore store, IAlertAccess access, ICurrentTenantService tenant, IAlertEvaluationSignal signal)
    : IRequestHandler<SaveSettingsCommand, Result<AlertSettingsDto>>
{
    public async Task<Result<AlertSettingsDto>> Handle(SaveSettingsCommand request, CancellationToken ct)
    {
        var viewer = await access.GetViewerAsync(ct);
        if (viewer is null || !viewer.CanManage)
            return Result<AlertSettingsDto>.Failed(ErrorType.Forbidden, "شما اجازه تغییر تنظیمات هشدار را ندارید");

        var categories = Enum.GetValues<AlertCategory>();
        var map = request.CategoryEnabled;
        if (map is null || categories.Any(c => !map.ContainsKey(AlertCatalog.CategoryName(c))) || map.Count != categories.Length)
            return Invalid("وضعیت هر هفت دسته‌بندی باید مشخص باشد");
        if (!TimeOnly.TryParseExact(request.DigestTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var digestTime))
            return Invalid("ساعت خلاصه روزانه باید به شکل HH:mm باشد");

        var result = await uow.ExecuteInTransactionAsync(async token =>
        {
            await uow.AcquireExclusiveLockAsync(AlertLocks.For(tenant.CurrentTenant.TenantId), token);
            var settings = await store.GetOrCreateSettingsAsync(token);
            if (!string.IsNullOrEmpty(request.Version) && !store.TrySetExpectedVersion(settings, request.Version))
                return Result<AlertSettingsDto>.Failed(ErrorType.Conflict, "نسخه تنظیمات معتبر نیست؛ صفحه را بارگذاری مجدد کنید");

            await store.AddReadyRulesAsync(settings, token); // before the switch changes: see AlertReadyRules

            var wasEnabled = settings.Enabled;
            var before = categories.Where(settings.IsCategoryEnabled).ToHashSet();

            settings.Enabled = request.Enabled;
            settings.FinanceEnabled = map["finance"];
            settings.ProjectEnabled = map["project"];
            settings.PhotoEnabled = map["photo"];
            settings.VideoEnabled = map["video"];
            settings.AlbumEnabled = map["album"];
            settings.TrackEnabled = map["track"];
            settings.ScheduleEnabled = map["schedule"];
            settings.DigestEnabled = request.DigestEnabled;
            settings.DigestTime = digestTime;
            var now = DateTime.UtcNow;
            settings.UpdatedAtUtc = now;
            settings.UpdatedById = viewer.UserId;

            // Off is not deletion: active alerts are cancelled (history kept) and their pending SMS work is dropped.
            if (wasEnabled && !settings.Enabled)
                await store.CancelActiveAsync(null, null, "ماژول هشدار غیرفعال شد", now, viewer.UserId, token);
            else
                foreach (var c in categories.Where(c => before.Contains(c) && !settings.IsCategoryEnabled(c)))
                    await store.CancelActiveAsync(null, c, "دسته‌بندی هشدار غیرفعال شد", now, viewer.UserId, token);

            store.AddEvent(new AlertEvent
            {
                AtUtc = now, Type = AlertEventType.SettingsChanged, ActorUserId = viewer.UserId, Text = "تنظیمات مرکز هشدار تغییر کرد",
            });

            var save = await uow.SaveChangesAsync(token);
            if (!save.Success)
                return Result<AlertSettingsDto>.Failed(save.ErrorType, save.Message);
            return Result<AlertSettingsDto>.Ok(AlertMapper.ToDto(settings, store));
        }, ct);
        if (result.Success)
            signal.MarkDirty(tenant.CurrentTenant.TenantId); // the manager sees the effect in seconds, not at the next sweep
        return result;
    }

    private static Result<AlertSettingsDto> Invalid(string message)
        => new() { Success = false, Message = message, ErrorType = ErrorType.Validation, NoSideEffects = true };
}
