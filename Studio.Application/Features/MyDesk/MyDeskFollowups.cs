using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.MyDesk;

/// <summary>An open case whose latest entry names the person as next responsible.</summary>
public record MyDeskFollowupDto(long TrackId, long DetailId, string FamilyTitle, string TypeTitle, string Description,
    string DueDate, string DueTime, bool IsToday, bool IsOverdue);

public record MyDeskFollowupEntryDto(string Date, string Time, string Description, string ByTitle, string NextDate, string NextTime);

/// <param name="Phones">The numbers to call, as the office stored them.</param>
public record MyDeskFollowupDetailDto(long TrackId, long DetailId, string FamilyTitle, string TypeTitle, List<string> Phones,
    List<MyDeskFollowupEntryDto> Entries);

public record GetMyDeskFollowupsQuery : IRequest<Result<List<MyDeskFollowupDto>>>;

public record GetMyDeskFollowupQuery(long TrackId) : IRequest<Result<MyDeskFollowupDetailDto>>;

/// <summary>
/// Records the result and hands the case back, dated today, to whoever assigned it. Closing it or choosing the next
/// person stays with the office.
/// </summary>
/// <param name="DetailId">The latest entry as it was shown; refused when somebody has moved the case on since.</param>
public record CompleteMyFollowupCommand(long TrackId, long DetailId, string Description) : IRequest<Result>;

public static class MyDeskFollowups
{
    /// <summary>One answer for a case that is closed, missing or somebody else's.</summary>
    public const string NotYoursMessage = "این پیگیری دیگر در انتظار شما نیست؛ فهرست را به‌روز کنید";

    public static DateTime Now() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, AlertTime.Tehran);

    /// <summary>The latest entry of an open case, if it is this person's turn; otherwise null.</summary>
    public static async Task<TrackDetail> CurrentAsync(IStudioUnitOfWork uow, long trackId, long userId, CancellationToken ct)
    {
        if (!await uow.Tracks.AnyAsync(x => x.Id == trackId && !x.IsCaseClosed, ct))
            return null;
        var latest = await uow.TrackDetails.AsNoTracking().Where(x => x.TrackId == trackId).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        return latest?.NextTrackById == userId && latest.NextMiladiDate != null ? latest : null;
    }
}

public class GetMyDeskFollowupsQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<GetMyDeskFollowupsQuery, Result<List<MyDeskFollowupDto>>>
{
    public async Task<Result<List<MyDeskFollowupDto>>> Handle(GetMyDeskFollowupsQuery request, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var today = MyDeskFollowups.Now().Date;
        var rows = await uow.Tracks.AsNoTracking()
            .Where(x => !x.IsCaseClosed)
            .Select(t => new
            {
                t.Id, FamilyTitle = t.Family.Title, TypeTitle = t.Type.Title,
                Last = t.Details.OrderByDescending(d => d.Id)
                    .Select(d => new { d.Id, d.NextDate, d.NextTime, d.NextMiladiDate, d.NextTrackById, d.Desc }).FirstOrDefault()
            })
            .Where(x => x.Last != null && x.Last.NextTrackById == userId && x.Last.NextMiladiDate != null)
            .OrderBy(x => x.Last.NextMiladiDate).ThenBy(x => x.Id)
            .Take(200)
            .ToListAsync(ct);

        return Result<List<MyDeskFollowupDto>>.Ok(rows.Select(x => new MyDeskFollowupDto(x.Id, x.Last.Id, x.FamilyTitle, x.TypeTitle,
            x.Last.Desc, x.Last.NextDate, x.Last.NextTime,
            x.Last.NextMiladiDate!.Value.Date == today, x.Last.NextMiladiDate.Value.Date < today)).ToList());
    }
}

public class GetMyDeskFollowupQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<GetMyDeskFollowupQuery, Result<MyDeskFollowupDetailDto>>
{
    public async Task<Result<MyDeskFollowupDetailDto>> Handle(GetMyDeskFollowupQuery request, CancellationToken ct)
    {
        var current = await MyDeskFollowups.CurrentAsync(uow, request.TrackId, currentUser.UserId, ct);
        if (current == null)
            return Result<MyDeskFollowupDetailDto>.NotFound(MyDeskFollowups.NotYoursMessage);

        var head = await uow.Tracks.AsNoTracking().Where(x => x.Id == request.TrackId)
            .Select(x => new
            {
                Family = x.Family.Title, Type = x.Type.Title, x.Family.Tel,
                Mother = x.Family.Mother.Mobile, Father = x.Family.Father.Mobile
            }).SingleAsync(ct);
        var entries = await uow.TrackDetails.AsNoTracking().Where(x => x.TrackId == request.TrackId).OrderByDescending(x => x.Id)
            .Select(x => new { x.Date, x.Time, x.Desc, x.CreatedBy.FirstName, x.CreatedBy.LastName, x.NextDate, x.NextTime })
            .ToListAsync(ct);

        return Result<MyDeskFollowupDetailDto>.Ok(new MyDeskFollowupDetailDto(request.TrackId, current.Id, head.Family, head.Type,
            new[] { head.Mother, head.Father, head.Tel }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList(),
            entries.Select(x => new MyDeskFollowupEntryDto(x.Date, x.Time, x.Desc, $"{x.FirstName} {x.LastName}".Trim(),
                x.NextDate, x.NextTime)).ToList()));
    }
}

public class CompleteMyFollowupCommandValidator : AbstractValidator<CompleteMyFollowupCommand>
{
    public CompleteMyFollowupCommandValidator()
        => RuleFor(x => x.Description)
            .NotEmpty().WithMessage("نتیجه پیگیری را بنویسید")
            .MaximumLength(500).WithMessage("نتیجه پیگیری حداکثر ۵۰۰ حرف است");
}

public class CompleteMyFollowupCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<CompleteMyFollowupCommand, Result>
{
    public Task<Result> Handle(CompleteMyFollowupCommand request, CancellationToken ct)
        => uow.ExecuteInTransactionAsync<Result>(async tct =>
        {
            // A double tap writes one entry: the second finds that it is no longer the person's turn.
            await uow.AcquireExclusiveLockAsync($"track:{request.TrackId}", tct);
            var current = await MyDeskFollowups.CurrentAsync(uow, request.TrackId, currentUser.UserId, tct);
            if (current == null || current.Id != request.DetailId)
                return Result.Conflict(MyDeskFollowups.NotYoursMessage);

            var now = MyDeskFollowups.Now();
            uow.TrackDetails.Add(new TrackDetail
            {
                TrackId = request.TrackId,
                Desc = request.Description.Trim(),
                Date = now.ToShamsi(),
                MiladiDate = now.Date,
                Time = now.ToString("HH:mm"),
                NextDate = now.ToShamsi(),
                NextMiladiDate = now.Date,
                NextTrackById = await AssignerAsync(current, tct)
            });
            var saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result.Ok("نتیجه ثبت شد و پیگیری به دفتر برگشت") : saved;
        }, ct);

    /// <summary>Whoever wrote the entry; the studio's admin when that is the person themself or somebody who has left.</summary>
    private async Task<long> AssignerAsync(TrackDetail current, CancellationToken ct)
        => current.CreatedById != currentUser.UserId && await uow.Users.AnyAsync(x => x.Id == current.CreatedById && x.Active, ct)
            ? current.CreatedById
            : await uow.UserRoles.Where(x => x.RoleId == (byte)Domain.Enums.Roles.Admin && x.Active && x.User.Active)
                .OrderBy(x => x.Id).Select(x => x.UserId).FirstAsync(ct);
}
