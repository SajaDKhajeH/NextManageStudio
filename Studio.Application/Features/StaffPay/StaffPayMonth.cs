using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Execution;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.StaffPay;

// «حقوق پرسنل»: the trial account of one month. Nothing is approved or paid here.

/// <param name="Amount">This person's salary of the month in that role.</param>
public sealed record StaffPaySalaryLineDto(string RoleTitle, decimal Amount, string FromMonth);

public sealed record StaffPayLineDto(PaySource Source, long SourceId, byte RoleId, string RoleTitle, StaffPayWork Work, long? ProjectId, string Title, string Day, string EarnedOn,
    bool DayUnknown, PayLineKind Kind, StaffPayUnit Unit, decimal Quantity, IReadOnlyList<PaySegment> Segments, decimal Amount, string RuleText,
    string InvoiceNumber, int SharedBy, decimal Received, string Reason);

public sealed record StaffPayPendingDto(PaySource Source, long SourceId, string RoleTitle, StaffPayWork Work, long? ProjectId, string Title, string Day, PayPendingReason Reason, decimal? Estimate);

public sealed record StaffPayPersonMonthDto(long UserId, string Name, bool Active, List<string> Roles, decimal Salary, decimal Commission, decimal Total,
    int IssueCount, List<StaffPaySalaryLineDto> Salaries, List<StaffPayLineDto> Lines, List<StaffPayPendingDto> Pending);

/// <param name="CanFill">The missing number can be typed right on the pay page.</param>
public sealed record StaffPayIssueDto(PayIssueCode Code, PaySource Source, long SourceId, long? UserId, string Person, byte RoleId, string RoleTitle, StaffPayWork Work,
    long? ProjectId, string Title, string Day, bool CanFill);

/// <summary>Somebody whose role has a fixed salary, but no amount was entered.</summary>
public sealed record StaffPayNoSalaryDto(long UserId, string Name, string RoleTitle);

/// <param name="Configured">False until a start date is chosen on the rates page.</param>
public sealed record StaffPayMonthDto(bool Configured, string Month, string MonthTitle, string FirstMonth, string CurrentMonth, string Currency,
    List<string> Warnings, List<StaffPayPersonMonthDto> People, List<StaffPayIssueDto> Issues, List<StaffPayNoSalaryDto> NoSalary);

/// <param name="Month">"1405/10"; empty = the current month.</param>
public record GetStaffPayMonthQuery(string Month) : IRequest<Result<StaffPayMonthDto>>;

public class GetStaffPayMonthQueryHandler(IStudioUnitOfWork uow, IStaffPayStore store, ICurrentTenantService tenant)
    : IRequestHandler<GetStaffPayMonthQuery, Result<StaffPayMonthDto>>
{
    public async Task<Result<StaffPayMonthDto>> Handle(GetStaffPayMonthQuery request, CancellationToken ct)
    {
        var today = StaffPayText.Today();
        var current = today[..7];
        var month = string.IsNullOrWhiteSpace(request.Month) ? current : StaffPayText.Month(request.Month);
        if (month == null)
            return Result<StaffPayMonthDto>.Invalid("ماه درست نیست");
        var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct);
        var currency = CustomerBalanceRules.CurrencyLabel(isToman);
        var settings = await store.SettingsAsync(ct);
        if (settings == null)
            return Result<StaffPayMonthDto>.Ok(new(false, month, StaffPayText.MonthTitle(month), current, current, currency, [], [], [], []));

        // A start date in the future is still shown as its own first month.
        var first = settings.StartDate[..7];
        var latest = string.CompareOrdinal(first, current) > 0 ? first : current;
        month = string.CompareOrdinal(month, first) < 0 ? first : string.CompareOrdinal(month, latest) > 0 ? latest : month;
        var last = StaffPayText.LastDay(month);

        var world = await store.WorldAsync(settings, isToman, today, ct);
        var result = PayCalculator.Calculate(world);
        var salaries = await store.SalariesAsync(ct);
        var salaryRoles = (await store.SalaryRolesAsync(ct)).Select(x => x.RoleId).ToHashSet();
        var holders = await uow.UserRoles.AsNoTracking().Where(x => x.Active && x.User.Active).Select(x => new { x.UserId, x.RoleId }).ToListAsync(ct);
        var titles = await uow.Roles.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Title, ct);
        var types = await uow.Items.AsNoTracking().Where(x => x.CategoryId == (short)Categories.ProjectType).ToDictionaryAsync(x => x.Id, x => x.Title, ct);

        var lines = result.Lines.Where(x => x.EarnedOn.StartsWith(month, StringComparison.Ordinal)).ToList();
        // What is still open shows from the month of its session on, until it is settled.
        bool Open(PayWork x) => string.CompareOrdinal(x.Day, last) <= 0;
        var pending = result.Pending.Where(x => Open(x.Work)).ToList();
        var issues = result.Issues.Where(x => Open(x.Work)).ToList();
        var fixedPay = salaries.Where(x => salaryRoles.Contains(x.RoleId)).GroupBy(x => (x.UserId, x.RoleId))
            .Select(x => x.LastOrDefault(s => string.CompareOrdinal(s.FromMonth, month) <= 0))
            .Where(x => x is { Amount: > 0 }).ToList();
        var salaryKnown = salaries.Where(x => string.CompareOrdinal(x.FromMonth, month) <= 0).Select(x => (x.UserId, x.RoleId)).ToHashSet();
        var noSalary = holders.Where(x => salaryRoles.Contains(x.RoleId) && !salaryKnown.Contains((x.UserId, x.RoleId))).Distinct().ToList();

        var ids = lines.Select(x => x.UserId).Concat(pending.Select(x => x.UserId)).Concat(fixedPay.Select(x => x.UserId))
            .Concat(issues.Where(x => x.Work.UserId != null).Select(x => x.Work.UserId.Value)).Concat(noSalary.Select(x => x.UserId)).ToHashSet();
        var names = await NamesAsync(ids, tenant.CurrentTenant.TenantId, ct);
        string Name(long id) => names.TryGetValue(id, out var name) ? name.Name : "شخص حذف‌شده";
        string Role(byte id) => titles.GetValueOrDefault(id);
        string RuleText(PayRule rule) => rule == null ? null
            : string.Join("، ", new[] { rule.UserId != null ? Name(rule.UserId.Value) : Role(rule.RoleId), rule.ProjectTypeId != null ? types.GetValueOrDefault(rule.ProjectTypeId.Value) : null }
                .Where(x => x != null)) + $" · از {rule.EffectiveFrom}";

        var people = ids.Where(id => lines.Any(x => x.UserId == id) || pending.Any(x => x.UserId == id) || fixedPay.Any(x => x.UserId == id) || issues.Any(x => x.Work.UserId == id))
            .Select(id =>
            {
                var mine = lines.Where(x => x.UserId == id).ToList();
                var myPending = pending.Where(x => x.UserId == id).ToList();
                var myIssues = issues.Where(x => x.Work.UserId == id).ToList();
                var mySalary = fixedPay.Where(x => x.UserId == id)
                    .Select(x => new StaffPaySalaryLineDto(Role(x.RoleId), StaffPayText.Money(x.Amount, x.IsToman, isToman), x.FromMonth)).ToList();
                var (salary, commission) = (mySalary.Sum(x => x.Amount), mine.Sum(x => x.Amount));
                return new StaffPayPersonMonthDto(id, Name(id), names.GetValueOrDefault(id).Active,
                    [.. mine.Select(x => x.Work.RoleId).Concat(myPending.Select(x => x.Work.RoleId)).Concat(myIssues.Select(x => x.Work.RoleId))
                        .Concat(fixedPay.Where(x => x.UserId == id).Select(x => x.RoleId)).Distinct().Select(Role)],
                    salary, commission, salary + commission, myIssues.Count, mySalary,
                    [.. mine.Select(x => new StaffPayLineDto(x.Work.Source, x.Work.SourceId, x.Work.RoleId, Role(x.Work.RoleId), x.Work.Work, x.Work.ProjectId, x.Work.Title,
                        x.Work.Day, x.EarnedOn, x.DayUnknown, x.Kind, x.Unit, x.Quantity, x.Segments, x.Amount, RuleText(x.Rule), x.Invoice?.Number, x.SharedBy, x.Received,
                        x.Work.ManualReason))],
                    [.. myPending.OrderBy(x => x.Work.Day, StringComparer.Ordinal).Select(x => new StaffPayPendingDto(x.Work.Source, x.Work.SourceId, Role(x.Work.RoleId), x.Work.Work,
                        x.Work.ProjectId, x.Work.Title, x.Work.Day, x.Reason, x.Estimate))]);
            }).OrderByDescending(x => x.Total).ThenBy(x => x.Name).ToList();

        return Result<StaffPayMonthDto>.Ok(new(true, month, StaffPayText.MonthTitle(month), first, latest, currency, Warnings(world), people,
            [.. issues.OrderBy(x => x.Code).ThenBy(x => x.Work.RoleId).ThenBy(x => x.Work.Day, StringComparer.Ordinal).Select(x => new StaffPayIssueDto(x.Code, x.Work.Source, x.Work.SourceId,
                x.Work.UserId, x.Work.UserId == null ? null : Name(x.Work.UserId.Value), x.Work.RoleId, Role(x.Work.RoleId), x.Work.Work, x.Work.ProjectId, x.Work.Title,
                x.Work.Day, x.Code is PayIssueCode.NoPhotoCount or PayIssueCode.NoSheetCount or PayIssueCode.NoFilmLength && x.Work.Source != PaySource.TeamRow))],
            [.. noSalary.Select(x => new StaffPayNoSalaryDto(x.UserId, Name(x.UserId), Role(x.RoleId))).OrderBy(x => x.RoleTitle).ThenBy(x => x.Name)]));
    }

    /// <summary>People who left are named too: what they earned is still theirs.</summary>
    private async Task<Dictionary<long, (string Name, bool Active)>> NamesAsync(HashSet<long> ids, int tenantId, CancellationToken ct)
        => (await uow.Users.IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                .Select(x => new { x.Id, x.FirstName, x.LastName, x.Active, x.Deleted }).ToListAsync(ct))
            .ToDictionary(x => x.Id, x => ($"{x.FirstName} {x.LastName}".Trim(), x.Active && !x.Deleted));

    /// <summary>Per-unit pay of design and film work waits for a step nobody chose.</summary>
    private static List<string> Warnings(PayWorld world)
    {
        bool Used(StaffPayWork work) => world.Rules.Any(x => x.Work == work && x.Method == StaffPayMethod.PerUnit);
        var missing = new List<string>();
        if (world.PhotoDoneStepId == null && Used(StaffPayWork.Photo)) missing.Add("عکس");
        if (world.AlbumDoneStepId == null && Used(StaffPayWork.Album)) missing.Add("آلبوم");
        if (world.VideoDoneStepId == null && Used(StaffPayWork.Video)) missing.Add("فیلم");
        return missing.Count == 0 ? [] : [$"مرحلهٔ پایان کار {string.Join(" و ", missing)} انتخاب نشده است؛ تا انتخاب آن، مزد این کارها فقط با زدن «انجام شد» روی همان کار یا پایان موفق پروژه قطعی می‌شود."];
    }
}

/// <summary>
/// Sets the amount of one work by hand: a number, «بدون دستمزد», or neither to go back to the rules. A team row keeps it in the
/// project itself, so the project form shows the same amount.
/// </summary>
public record SetStaffPayAmountCommand(PaySource Source, long SourceId, long UserId, decimal? Amount, bool NoPay, string Reason) : IRequest<Result>;

public class SetStaffPayAmountCommandValidator : AbstractValidator<SetStaffPayAmountCommand>
{
    public SetStaffPayAmountCommandValidator()
    {
        RuleFor(x => x.Source).IsInEnum().WithMessage("کار انتخاب‌شده درست نیست");
        RuleFor(x => x.Amount).Must((x, amount) => x.NoPay || amount == null || amount > 0 && amount <= SaveStaffPayRuleCommandValidator.MaxMoney)
            .WithMessage("مبلغ باید بیشتر از صفر باشد؛ برای پرداخت نکردن «بدون دستمزد» را انتخاب کنید");
        RuleFor(x => x.Reason).MaximumLength(StaffPayManualAmount.ReasonMaxLength).WithMessage("توضیح حداکثر ۳۰۰ حرف باشد");
    }
}

public class SetStaffPayAmountCommandHandler(IStudioUnitOfWork uow, IStaffPayStore store, StaffPayWriter writer, ICurrentUserService user)
    : IRequestHandler<SetStaffPayAmountCommand, Result>
{
    public Task<Result> Handle(SetStaffPayAmountCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        var isToman = await writer.IsTomanAsync(ct);
        var team = uow.ProjectTimes.SelectMany(x => x.Staffs);
        var row = request.Source switch
        {
            PaySource.TeamRow => await team.FirstOrDefaultAsync(x => x.Id == request.SourceId && x.StaffUserRole.UserId == request.UserId, ct),
            PaySource.Appointment => await team.FirstOrDefaultAsync(x => x.ProjectTime.ScheduleId == request.SourceId && x.StaffUserRole.UserId == request.UserId
                                                                         && x.StaffUserRole.RoleId == (byte)Domain.Enums.Roles.Reservation, ct),
            _ => null
        };
        if (request.Source == PaySource.TeamRow && row == null)
            return Result.NotFound(NotFound);
        if (row != null)
        {
            row.Fee = new IranianMoney(request.NoPay ? 0 : request.Amount ?? 0, isToman);
            row.NoPay = request.NoPay;
            if (request.Source == PaySource.TeamRow)
                return Result.Ok();
        }

        var (work, role) = request.Source switch
        {
            PaySource.Appointment => (StaffPayWork.Appointment, Domain.Enums.Roles.Reservation),
            PaySource.Photo => (StaffPayWork.Photo, Domain.Enums.Roles.Designer),
            PaySource.Album => (StaffPayWork.Album, Domain.Enums.Roles.Designer),
            _ => (StaffPayWork.Video, Domain.Enums.Roles.Editor)
        };
        var exists = request.Source switch
        {
            PaySource.Appointment => await uow.Schedules.AnyAsync(x => x.Id == request.SourceId && x.ReservationPersonnelId == request.UserId, ct),
            PaySource.Photo => await uow.ProjectPhotos.AnyAsync(x => x.Id == request.SourceId && x.DesignerId == request.UserId, ct),
            PaySource.Album => await uow.ProjectAlbums.AnyAsync(x => x.Id == request.SourceId && x.DesignerId == request.UserId, ct),
            _ => await uow.ProjectVideos.AnyAsync(x => x.Id == request.SourceId && x.EditorId == request.UserId, ct)
        };
        if (!exists)
            return Result.NotFound(NotFound);

        var now = DateTime.UtcNow;
        var previous = await store.ManualAmountAsync(work, request.SourceId, (byte)role, request.UserId, ct);
        if (previous != null)
        {
            (previous.RemovedAtUtc, previous.RemovedById) = (now, user.UserId);
            await uow.SaveChangesAsync(ct);
        }
        // A booking that is on the project's team keeps its amount there.
        if (row == null && (request.NoPay || request.Amount != null))
            store.Add(new StaffPayManualAmount
            {
                Work = work, SourceId = request.SourceId, RoleId = (byte)role, UserId = request.UserId, Amount = request.NoPay ? 0 : request.Amount.Value, IsToman = isToman,
                NoPay = request.NoPay, Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(), CreatedAtUtc = now, CreatedById = user.UserId
            });
        return Result.Ok();
    }, cancellationToken);

    private const string NotFound = "این کار پیدا نشد یا مسئول آن عوض شده است؛ صفحه را تازه کنید";
}

/// <summary>Fills the missing number of a work: selected photos, album sheets or film minutes. Written on the project itself.</summary>
public record SetStaffPayQuantityCommand(PaySource Source, long SourceId, int Quantity) : IRequest<Result>;

public class SetStaffPayQuantityCommandValidator : AbstractValidator<SetStaffPayQuantityCommand>
{
    public SetStaffPayQuantityCommandValidator()
    {
        RuleFor(x => x.Source).Must(x => x is PaySource.Photo or PaySource.Album or PaySource.Video).WithMessage("کار انتخاب‌شده درست نیست");
        RuleFor(x => x.Quantity).InclusiveBetween(1, 100_000).WithMessage("تعداد باید بیشتر از صفر باشد");
    }
}

public class SetStaffPayQuantityCommandHandler(IStudioUnitOfWork uow, StaffPayWriter writer) : IRequestHandler<SetStaffPayQuantityCommand, Result>
{
    public Task<Result> Handle(SetStaffPayQuantityCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        // Only a missing number is filled here; a recorded one is changed in the project.
        const string recorded = "این عدد قبلاً ثبت شده است؛ آن را در خود پروژه تغییر دهید";
        switch (request.Source)
        {
            case PaySource.Photo when await uow.ProjectPhotos.FirstOrDefaultAsync(x => x.Id == request.SourceId, ct) is { } photo:
                if (photo.SelectCount != null) return Result.Conflict(recorded);
                photo.SelectCount = request.Quantity;
                return Result.Ok();
            case PaySource.Album when await uow.ProjectAlbums.FirstOrDefaultAsync(x => x.Id == request.SourceId, ct) is { } album:
                if (album.PageCount != null || album.ExtraPageCount != null) return Result.Conflict(recorded);
                album.PageCount = request.Quantity;
                return Result.Ok();
            case PaySource.Video when await uow.ProjectVideos.FirstOrDefaultAsync(x => x.Id == request.SourceId, ct) is { } video:
                if (video.VideoLength > 0) return Result.Conflict(recorded);
                video.VideoLength = request.Quantity;
                return Result.Ok();
            default:
                return Result.NotFound("این کار پیدا نشد؛ صفحه را تازه کنید");
        }
    }, cancellationToken);
}

/// <summary>Writes the month to an Excel file.</summary>
public interface IStaffPayExporter
{
    byte[] Export(StaffPayMonthDto month);
}

public record ExportStaffPayMonthQuery(string Month) : IRequest<Result<byte[]>>;

public class ExportStaffPayMonthQueryHandler(ISender mediator, IStaffPayExporter exporter) : IRequestHandler<ExportStaffPayMonthQuery, Result<byte[]>>
{
    public async Task<Result<byte[]>> Handle(ExportStaffPayMonthQuery request, CancellationToken ct)
    {
        var month = await mediator.Send(new GetStaffPayMonthQuery(request.Month), ct);
        return !month.Success ? month.Failed<byte[]>()
            : !month.Data.Configured ? Result<byte[]>.Invalid(StaffPayMessages.NotConfigured)
            : Result<byte[]>.Ok(exporter.Export(month.Data));
    }
}
