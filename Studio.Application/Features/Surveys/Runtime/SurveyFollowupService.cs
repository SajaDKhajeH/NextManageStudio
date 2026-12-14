using Microsoft.Extensions.Logging;
using Studio.Application.Features.Alerts;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Surveys.Runtime;

/// <summary>
/// Opens the real tracking case (<c>Track</c> + first <c>TrackDetail</c>, the same rows ManageTracking shows) for each low
/// answer. The follow-up row is written together with the answer, so a failure here only delays the case: attempts are
/// durable and bounded, and the case id stored is the real one — never invented.
/// </summary>
public sealed class SurveyFollowupService(IStudioUnitOfWork uow, ILogger<SurveyFollowupService> logger)
{
    private const int BatchSize = 20;
    private const int MaxAttempts = 8;

    public async Task<int> RunAsync(int tenantId, DateTime now, CancellationToken ct)
    {
        uow.UseTenant(tenantId);
        var ids = await uow.SurveyFollowups.AsNoTracking()
            .Where(f => f.TrackingCaseId == null && f.AttemptCount < MaxAttempts && (f.NextAttemptAtUtc == null || f.NextAttemptAtUtc <= now))
            .OrderBy(f => f.Id).Select(f => f.Id).Take(BatchSize).ToListAsync(ct);
        var created = 0;
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (await CreateCaseAsync(id, now, ct))
                    created++;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Survey follow-up {FollowupId} of tenant {TenantId} failed", id, tenantId);
                uow.DiscardPendingChanges();
            }
        }
        return created;
    }

    private async Task<bool> CreateCaseAsync(long id, DateTime now, CancellationToken ct)
    {
        var f = await uow.SurveyFollowups.FirstOrDefaultAsync(x => x.Id == id && x.TrackingCaseId == null, ct);
        if (f is null)
            return false;

        var typeId = await uow.SurveySettings.AsNoTracking().Select(s => s.TrackingTypeId).FirstOrDefaultAsync(ct);
        var familyId = await uow.Projects.AsNoTracking().Where(p => p.Id == f.ProjectId).Select(p => (long?)p.FamilyId).FirstOrDefaultAsync(ct);
        string problem = null;
        if (typeId is null)
            problem = "نوع پیگیری در تنظیمات نظرسنجی انتخاب نشده است";
        else if (familyId is null)
            problem = "پروژه یافت نشد";
        else if (!await uow.Items.AnyAsync(i => i.Id == typeId && i.CategoryId == (short)Categories.TrackType, ct))
            problem = "نوع پیگیری انتخاب‌شده معتبر نیست";

        if (problem is not null)
        {
            // A missing setting is not the case's fault: retry later without burning the attempt budget.
            if (typeId is not null)
                f.AttemptCount++;
            f.LastError = problem;
            f.NextAttemptAtUtc = now.AddMinutes(30);
            await uow.SaveChangesAsync(ct);
            return false;
        }

        long? assignee = f.AssigneeUserId is long a && await uow.Users.AnyAsync(u => u.Id == a, ct) ? a : null;
        var local = AlertTime.ToTehran(now);
        var due = AlertTime.ToTehran(f.DueAtUtc);
        var track = new Track { FamilyId = familyId.Value, TypeId = typeId.Value, IsCaseClosed = false };
        var detail = new TrackDetail
        {
            Track = track,
            Desc = f.Note,
            Date = local.ToShamsi(),
            MiladiDate = local.Date,
            Time = local.ToString("HH:mm"),
            NextDate = due.ToShamsi(),
            NextMiladiDate = due.Date,
            NextTime = due.ToString("HH:mm"),
            NextTrackById = assignee
        };

        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            uow.Tracks.Add(track);
            uow.TrackDetails.Add(detail);
            var first = await uow.SaveChangesAsync(tct);
            if (!first.Success)
                return first;
            f.TrackingCaseId = track.Id;
            f.LastTrackId = detail.Id;
            f.LastError = null;
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (!result.Success)
        {
            uow.DiscardPendingChanges();
            var again = await uow.SurveyFollowups.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (again is not null)
            {
                again.AttemptCount++;
                again.LastError = "ساخت پرونده پیگیری ناموفق بود";
                again.NextAttemptAtUtc = now.AddMinutes(30);
                await uow.SaveChangesAsync(ct);
            }
            return false;
        }
        return true;
    }
}
