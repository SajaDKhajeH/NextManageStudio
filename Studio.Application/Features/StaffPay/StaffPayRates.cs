using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Roles;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.StaffPay;

// «نرخ‌ها»: what the studio pays each role, and the exceptions.

public sealed record StaffPaySettingsDto(string StartDate, long? PhotoDoneStepId, long? VideoDoneStepId, long? AlbumDoneStepId);

public sealed record StaffPayRuleDto(long Id, long? UserId, long? ProjectTypeId, string EffectiveFrom, StaffPayMethod Method, StaffPayUnit Unit, decimal Rate,
    StaffPayPercentBase PercentBase, StaffPayEarnWhen EarnWhen, long? ProjectStatusId, List<PayTier> Tiers, List<StaffPayText.ClipAmount> ClipAmounts,
    string SavedBy, string SavedOn);

public sealed record StaffPayCardDto(StaffPayWork Work, IReadOnlyList<StaffPayUnit> Units, List<StaffPayRuleDto> Rules);
public sealed record StaffPaySalaryDto(long Id, string FromMonth, decimal Amount);
/// <param name="Active">Still active and still has the role.</param>
public sealed record StaffPayPersonDto(long UserId, string Name, bool Active, List<StaffPaySalaryDto> Salaries);
public sealed record StaffPayRoleDto(byte RoleId, string Title, bool HasSalary, List<StaffPayPersonDto> People, List<StaffPayCardDto> Cards);

/// <param name="Settings">Null until the start date is chosen.</param>
public sealed record StaffPayRatesDto(StaffPaySettingsDto Settings, string Today, string Currency, List<StaffPayRoleDto> Roles, List<ItemComboBoxDto> ProjectTypes,
    List<ItemComboBoxDto> PhotoSteps, List<ItemComboBoxDto> VideoSteps, List<ItemComboBoxDto> AlbumSteps, List<ItemComboBoxDto> Statuses, List<ItemComboBoxDto> ClipTypes);

public record GetStaffPayRatesQuery : IRequest<Result<StaffPayRatesDto>>;

public class GetStaffPayRatesQueryHandler(IStudioUnitOfWork uow, IStaffPayStore store, ICurrentTenantService tenant)
    : IRequestHandler<GetStaffPayRatesQuery, Result<StaffPayRatesDto>>
{
    public async Task<Result<StaffPayRatesDto>> Handle(GetStaffPayRatesQuery request, CancellationToken ct)
    {
        var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct);
        var settings = await store.SettingsAsync(ct);
        var rules = await store.RulesAsync(ct);
        var salaries = await store.SalariesAsync(ct);
        var salaryRoles = (await store.SalaryRolesAsync(ct)).Select(x => x.RoleId).ToHashSet();
        var available = (await RoleActivation.AvailableAsync(uow, ct)).Select(x => x.Id).ToHashSet();
        var team = (await RoleActivation.TeamAsync(uow, ct)).Select(x => x.Id).ToHashSet();
        var catalog = await uow.Roles.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);
        var titles = catalog.ToDictionary(x => x.Id, x => x.Title);
        var holders = await uow.UserRoles.AsNoTracking().Select(x => new { x.UserId, x.RoleId, Active = x.Active && x.User.Active }).ToListAsync(ct);
        var names = await ExecutionPeople.NamesAsync(uow,
            holders.Select(x => x.UserId).Concat(rules.Select(x => x.CreatedById)).Concat(rules.Where(x => x.UserId != null).Select(x => x.UserId.Value))
                .Concat(salaries.Select(x => x.UserId)), ct);

        StaffPayRuleDto Rule(StaffPayRule row)
        {
            var x = StaffPayText.ToRule(row, isToman);
            return new(x.Id, x.UserId, x.ProjectTypeId, x.EffectiveFrom, x.Method, x.Unit, x.Rate, x.PercentBase, x.EarnWhen, x.ProjectStatusId,
                [.. x.Tiers], [.. x.ClipAmounts.Select(c => new StaffPayText.ClipAmount(c.Key, c.Value))],
                names.GetValueOrDefault(row.CreatedById), ExecutionRules.Day(row.CreatedAtUtc));
        }

        var roles = new List<StaffPayRoleDto>();
        foreach (var role in StaffPayCatalog.PaidRoles.Concat(catalog.Select(x => (Domain.Enums.Roles)x.Id).Where(x => x.IsCustom())))
        {
            var id = (byte)role;
            var roleRules = rules.Where(x => x.RoleId == id).ToList();
            var people = holders.Where(x => x.RoleId == id).GroupBy(x => x.UserId).ToDictionary(x => x.Key, x => x.Any(y => y.Active));
            // Somebody who lost the role keeps being listed while a rate or salary names them.
            foreach (var userId in roleRules.Where(x => x.UserId != null).Select(x => x.UserId.Value).Concat(salaries.Where(x => x.RoleId == id).Select(x => x.UserId)))
                people.TryAdd(userId, false);
            // An added role is paid for its rows in a project team, so one without the column has no rates.
            var offered = (role.IsCustom() ? team : available).Contains(id);
            if (!offered && roleRules.Count == 0 && (people.Count == 0 || role.IsCustom() && salaries.All(x => x.RoleId != id)))
                continue;
            roles.Add(new StaffPayRoleDto(id, titles.GetValueOrDefault(id), salaryRoles.Contains(id),
                [.. people.Where(x => names.ContainsKey(x.Key)).Select(x => new StaffPayPersonDto(x.Key, names[x.Key], x.Value,
                    [.. salaries.Where(s => s.RoleId == id && s.UserId == x.Key)
                        .Select(s => new StaffPaySalaryDto(s.Id, s.FromMonth, StaffPayText.Money(s.Amount, s.IsToman, isToman)))]))
                    .OrderByDescending(x => x.Active).ThenBy(x => x.Name)],
                [.. StaffPayCatalog.CardsOf(role).Select(c => new StaffPayCardDto(c.Work, c.Units, [.. roleRules.Where(x => x.Work == c.Work).Select(Rule)]))]));
        }

        var categories = new[] { Categories.ProjectType, Categories.DesignerSteps, Categories.EditorSteps, Categories.AlbumSteps, Categories.ClipType }.Select(x => (short)x).ToList();
        var items = await uow.Items.AsNoTracking().Where(x => categories.Contains(x.CategoryId) && x.Active).OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .Select(x => new { x.CategoryId, x.Id, x.Title }).ToListAsync(ct);
        List<ItemComboBoxDto> Of(Categories category) => [.. items.Where(x => x.CategoryId == (short)category).Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title })];
        var statuses = await uow.ProjectStatuses.AsNoTracking().Where(x => x.Active && x.StepKey != Domain.Enums.ProjectStatuses.FailedFinished).OrderBy(x => x.Priority)
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title }).ToListAsync(ct);

        return Result<StaffPayRatesDto>.Ok(new StaffPayRatesDto(
            settings == null ? null : new(settings.StartDate, settings.PhotoDoneStepId, settings.VideoDoneStepId, settings.AlbumDoneStepId),
            StaffPayText.Today(), CustomerBalanceRules.CurrencyLabel(isToman), roles, Of(Categories.ProjectType), Of(Categories.DesignerSteps),
            Of(Categories.EditorSteps), Of(Categories.AlbumSteps), statuses, Of(Categories.ClipType)));
    }
}

/// <summary>Runs a pay change alone in the studio, so two saves cannot leave two rates for one day.</summary>
public sealed class StaffPayWriter(IStudioUnitOfWork uow, ICurrentTenantService tenant)
{
    public Task<Result> RunAsync(Func<CancellationToken, Task<Result>> change, CancellationToken ct)
        => uow.ExecuteInTransactionAsync(async token =>
        {
            await uow.AcquireExclusiveLockAsync($"staff-pay:{tenant.CurrentTenant.TenantId}", token);
            var result = await change(token);
            return result.Success ? await uow.SaveChangesAsync(token) : result;
        }, ct);

    public Task<bool> IsTomanAsync(CancellationToken ct) => CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct);
}

public record SaveStaffPaySettingsCommand(string StartDate, long? PhotoDoneStepId, long? VideoDoneStepId, long? AlbumDoneStepId) : IRequest<Result>;

public class SaveStaffPaySettingsCommandValidator : AbstractValidator<SaveStaffPaySettingsCommand>
{
    public SaveStaffPaySettingsCommandValidator()
        => RuleFor(x => x.StartDate).Must(x => StaffPayText.Day(x) != null).WithMessage("تاریخ شروع را درست وارد کنید، مثل ۱۴۰۵/۱۰/۰۱");
}

public class SaveStaffPaySettingsCommandHandler(IStudioUnitOfWork uow, IStaffPayStore store, StaffPayWriter writer, ICurrentUserService user)
    : IRequestHandler<SaveStaffPaySettingsCommand, Result>
{
    public Task<Result> Handle(SaveStaffPaySettingsCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        foreach (var (id, category) in new[]
                 {
                     (request.PhotoDoneStepId, Categories.DesignerSteps), (request.VideoDoneStepId, Categories.EditorSteps), (request.AlbumDoneStepId, Categories.AlbumSteps)
                 })
            if (id != null && !await uow.Items.AnyAsync(x => x.Id == id && x.CategoryId == (short)category, ct))
                return Result.Invalid("مرحلهٔ پایان کار انتخاب‌شده پیدا نشد؛ صفحه را تازه کنید");

        var settings = await store.SettingsAsync(ct);
        if (settings == null)
            store.Add(settings = new StaffPaySettings());
        settings.StartDate = StaffPayText.Day(request.StartDate);
        settings.PhotoDoneStepId = request.PhotoDoneStepId;
        settings.VideoDoneStepId = request.VideoDoneStepId;
        settings.AlbumDoneStepId = request.AlbumDoneStepId;
        settings.UpdatedAtUtc = DateTime.UtcNow;
        settings.UpdatedById = user.UserId;
        return Result.Ok();
    }, cancellationToken);
}

public class SaveStaffPayRuleCommand : IRequest<Result>
{
    public byte RoleId { get; set; }
    public StaffPayWork Work { get; set; }
    public long? UserId { get; set; }
    public long? ProjectTypeId { get; set; }
    public string EffectiveFrom { get; set; }
    public StaffPayMethod Method { get; set; }
    public StaffPayUnit Unit { get; set; } = StaffPayUnit.Job;
    public decimal Rate { get; set; }
    public StaffPayPercentBase PercentBase { get; set; } = StaffPayPercentBase.AfterDiscount;
    public StaffPayEarnWhen EarnWhen { get; set; } = StaffPayEarnWhen.WorkDone;
    public long? ProjectStatusId { get; set; }
    public List<PayTier> Tiers { get; set; } = [];
    public List<StaffPayText.ClipAmount> ClipAmounts { get; set; } = [];
}

public class SaveStaffPayRuleCommandValidator : AbstractValidator<SaveStaffPayRuleCommand>
{
    public const decimal MaxMoney = 100_000_000_000;

    public SaveStaffPayRuleCommandValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x).Must(x => StaffPayCatalog.Find(x.RoleId, x.Work) != null).WithMessage("این نقش روش پرداخت ندارد");
        RuleFor(x => x.EffectiveFrom).Must(x => StaffPayText.Day(x) != null).WithMessage("تاریخ شروع نرخ را درست وارد کنید، مثل ۱۴۰۵/۱۰/۰۱");
        RuleFor(x => x.Method).IsInEnum().WithMessage("روش کارمزد را انتخاب کنید");
        RuleFor(x => x).Must(x => x.Method != StaffPayMethod.SameAsGeneral || x.UserId != null || x.ProjectTypeId != null)
            .WithMessage("پایان استثنا فقط برای استثناهاست");
        When(x => x.Method == StaffPayMethod.PerUnit, () =>
        {
            RuleFor(x => x).Must(x => StaffPayCatalog.Find(x.RoleId, x.Work)?.Units.Contains(x.Unit) == true).WithMessage("واحد کار را انتخاب کنید");
            RuleFor(x => x.Rate).GreaterThan(0).LessThanOrEqualTo(MaxMoney).WithMessage("مبلغ هر واحد را وارد کنید");
            RuleFor(x => x.EarnWhen).Must((x, when) => when is StaffPayEarnWhen.WorkDone or StaffPayEarnWhen.InvoicePaid
                    || when == StaffPayEarnWhen.ProjectStatus && x.ProjectStatusId != null
                    || when == StaffPayEarnWhen.DepositPaid && x.Work == StaffPayWork.Appointment)
                .WithMessage("زمان قطعی شدن را کامل انتخاب کنید");
        });
        When(x => x.Method == StaffPayMethod.Percent, () =>
        {
            RuleFor(x => x.Rate).GreaterThan(0).LessThanOrEqualTo(100).WithMessage("درصد باید بیشتر از صفر و حداکثر ۱۰۰ باشد");
            RuleFor(x => x.PercentBase).IsInEnum().WithMessage("مبنای درصد را انتخاب کنید");
        });
        When(x => x.Method is StaffPayMethod.PerUnit or StaffPayMethod.Percent && x.Tiers is { Count: > 0 }, () =>
        {
            RuleFor(x => x.ProjectTypeId).Null().WithMessage("پله برای نقش یا شخص تعریف می‌شود، نه برای یک نوع پروژه");
            RuleFor(x => x.Tiers).Must(x => x.Count < StaffPayRule.MaxTiers).WithMessage("حداکثر چهار پله ممکن است");
            RuleFor(x => x.Tiers).Must(x => x.All(t => t.Above > 0) && x.Zip(x.Skip(1)).All(p => p.Second.Above > p.First.Above))
                .WithMessage("مرز هر پله باید از پلهٔ قبلی بیشتر باشد");
            RuleFor(x => x).Must(x => x.Tiers.All(t => t.Rate > 0 && t.Rate <= (x.Method == StaffPayMethod.Percent ? 100 : MaxMoney)))
                .WithMessage("نرخ همهٔ پله‌ها را درست وارد کنید");
        });
        When(x => x.ClipAmounts is { Count: > 0 }, () =>
            RuleFor(x => x.ClipAmounts).Must(x => x.Count <= 50 && x.All(c => c.Amount > 0 && c.Amount <= MaxMoney) && x.DistinctBy(c => c.ClipTypeId).Count() == x.Count)
                .WithMessage("مبلغ نوع کلیپ‌ها را درست وارد کنید"));
    }
}

public class SaveStaffPayRuleCommandHandler(IStudioUnitOfWork uow, IStaffPayStore store, StaffPayWriter writer, ICurrentUserService user)
    : IRequestHandler<SaveStaffPayRuleCommand, Result>
{
    public Task<Result> Handle(SaveStaffPayRuleCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        if (await store.SettingsAsync(ct) == null)
            return Result.Invalid(StaffPayMessages.NotConfigured);
        if (!await uow.Roles.AnyAsync(x => x.Id == request.RoleId, ct))
            return Result.Invalid("این نقش پیدا نشد؛ صفحه را تازه کنید");
        if (request.UserId != null && !await uow.UserRoles.AnyAsync(x => x.UserId == request.UserId && x.RoleId == request.RoleId, ct))
            return Result.Invalid("این شخص نقش انتخاب‌شده را ندارد");
        if (request.ProjectTypeId != null && !await uow.Items.AnyAsync(x => x.Id == request.ProjectTypeId && x.CategoryId == (short)Categories.ProjectType, ct))
            return Result.Invalid("نوع پروژه پیدا نشد");
        var byUnit = request.Method == StaffPayMethod.PerUnit;
        var byPercent = request.Method == StaffPayMethod.Percent;
        var status = byUnit && request.EarnWhen == StaffPayEarnWhen.ProjectStatus ? request.ProjectStatusId : null;
        if (status != null && !await uow.ProjectStatuses.AnyAsync(x => x.Id == status && x.StepKey != Domain.Enums.ProjectStatuses.FailedFinished, ct))
            return Result.Invalid("وضعیت پروژه پیدا نشد");
        var clips = byUnit && request.Work == StaffPayWork.Video ? request.ClipAmounts ?? [] : [];
        var clipIds = clips.Select(x => x.ClipTypeId).ToList();
        if (clipIds.Count > 0 && await uow.Items.CountAsync(x => clipIds.Contains(x.Id) && x.CategoryId == (short)Categories.ClipType, ct) != clipIds.Count)
            return Result.Invalid("نوع کلیپ پیدا نشد");

        var from = StaffPayText.Day(request.EffectiveFrom);
        var now = DateTime.UtcNow;
        // A rate of the same day is replaced; the old row stays as history.
        foreach (var same in (await store.RulesAsync(ct)).Where(x => x.RoleId == request.RoleId && x.Work == request.Work && x.UserId == request.UserId
                                                                     && x.ProjectTypeId == request.ProjectTypeId && x.EffectiveFrom == from))
            (same.RemovedAtUtc, same.RemovedById) = (now, user.UserId);
        await uow.SaveChangesAsync(ct); // frees the unique key before the new row takes it
        store.Add(new StaffPayRule
        {
            RoleId = request.RoleId, Work = request.Work, UserId = request.UserId, ProjectTypeId = request.ProjectTypeId, EffectiveFrom = from,
            Method = request.Method, Unit = byUnit ? request.Unit : StaffPayUnit.Job, Rate = byUnit || byPercent ? request.Rate : 0, IsToman = await writer.IsTomanAsync(ct),
            PercentBase = byPercent ? request.PercentBase : StaffPayPercentBase.AfterDiscount,
            EarnWhen = byUnit ? request.EarnWhen : StaffPayEarnWhen.WorkDone, ProjectStatusId = status,
            TiersJson = byUnit || byPercent ? StaffPayText.Write(request.Tiers ?? []) : null, ClipAmountsJson = StaffPayText.Write(clips),
            CreatedAtUtc = now, CreatedById = user.UserId
        });
        return Result.Ok();
    }, cancellationToken);
}

/// <summary>Takes back one version of a rule, for one entered by mistake. To end an exception, save it with «مثل قانون عمومی».</summary>
public record RemoveStaffPayRuleCommand(long Id) : IRequest<Result>;

public class RemoveStaffPayRuleCommandHandler(IStaffPayStore store, StaffPayWriter writer, ICurrentUserService user) : IRequestHandler<RemoveStaffPayRuleCommand, Result>
{
    public Task<Result> Handle(RemoveStaffPayRuleCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        var rule = (await store.RulesAsync(ct)).FirstOrDefault(x => x.Id == request.Id);
        if (rule == null)
            return Result.NotFound("این نرخ پیدا نشد؛ صفحه را تازه کنید");
        (rule.RemovedAtUtc, rule.RemovedById) = (DateTime.UtcNow, user.UserId);
        return Result.Ok();
    }, cancellationToken);
}

public record SetStaffPaySalaryRoleCommand(byte RoleId, bool HasSalary) : IRequest<Result>;

public class SetStaffPaySalaryRoleCommandHandler(IStudioUnitOfWork uow, IStaffPayStore store, StaffPayWriter writer) : IRequestHandler<SetStaffPaySalaryRoleCommand, Result>
{
    public Task<Result> Handle(SetStaffPaySalaryRoleCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        if (await store.SettingsAsync(ct) == null)
            return Result.Invalid(StaffPayMessages.NotConfigured);
        if (StaffPayCatalog.CardsOf((Domain.Enums.Roles)request.RoleId).Count == 0 || !await uow.Roles.AnyAsync(x => x.Id == request.RoleId, ct))
            return Result.Invalid("این نقش روش پرداخت ندارد");
        var row = (await store.SalaryRolesAsync(ct)).FirstOrDefault(x => x.RoleId == request.RoleId);
        if (request.HasSalary && row == null)
            store.Add(new StaffPaySalaryRole { RoleId = request.RoleId });
        else if (!request.HasSalary && row != null)
            store.Delete(row);
        return Result.Ok();
    }, cancellationToken);
}

/// <param name="Amount">Zero ends the salary from that month on.</param>
public record SaveStaffPaySalaryCommand(byte RoleId, long UserId, string FromMonth, decimal Amount) : IRequest<Result>;

public class SaveStaffPaySalaryCommandValidator : AbstractValidator<SaveStaffPaySalaryCommand>
{
    public SaveStaffPaySalaryCommandValidator()
    {
        RuleFor(x => x.FromMonth).Must(x => StaffPayText.Month(x) != null).WithMessage("ماه شروع را انتخاب کنید");
        RuleFor(x => x.Amount).InclusiveBetween(0, SaveStaffPayRuleCommandValidator.MaxMoney).WithMessage("مبلغ حقوق را درست وارد کنید");
    }
}

public class SaveStaffPaySalaryCommandHandler(IStudioUnitOfWork uow, IStaffPayStore store, StaffPayWriter writer, ICurrentUserService user)
    : IRequestHandler<SaveStaffPaySalaryCommand, Result>
{
    public Task<Result> Handle(SaveStaffPaySalaryCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        if ((await store.SalaryRolesAsync(ct)).All(x => x.RoleId != request.RoleId))
            return Result.Invalid("اول حقوق ثابت را برای این نقش روشن کنید");
        var salaries = await store.SalariesAsync(ct);
        if (!await uow.UserRoles.AnyAsync(x => x.UserId == request.UserId && x.RoleId == request.RoleId, ct)
            && !salaries.Any(x => x.UserId == request.UserId && x.RoleId == request.RoleId))
            return Result.Invalid("این شخص نقش انتخاب‌شده را ندارد");

        var month = StaffPayText.Month(request.FromMonth);
        var now = DateTime.UtcNow;
        foreach (var same in salaries.Where(x => x.RoleId == request.RoleId && x.UserId == request.UserId && x.FromMonth == month))
            (same.RemovedAtUtc, same.RemovedById) = (now, user.UserId);
        await uow.SaveChangesAsync(ct);
        store.Add(new StaffPaySalary
        {
            RoleId = request.RoleId, UserId = request.UserId, FromMonth = month, Amount = request.Amount, IsToman = await writer.IsTomanAsync(ct),
            CreatedAtUtc = now, CreatedById = user.UserId
        });
        return Result.Ok();
    }, cancellationToken);
}

public record RemoveStaffPaySalaryCommand(long Id) : IRequest<Result>;

public class RemoveStaffPaySalaryCommandHandler(IStaffPayStore store, StaffPayWriter writer, ICurrentUserService user) : IRequestHandler<RemoveStaffPaySalaryCommand, Result>
{
    public Task<Result> Handle(RemoveStaffPaySalaryCommand request, CancellationToken cancellationToken) => writer.RunAsync(async ct =>
    {
        var salary = (await store.SalariesAsync(ct)).FirstOrDefault(x => x.Id == request.Id);
        if (salary == null)
            return Result.NotFound("این حقوق پیدا نشد؛ صفحه را تازه کنید");
        (salary.RemovedAtUtc, salary.RemovedById) = (DateTime.UtcNow, user.UserId);
        return Result.Ok();
    }, cancellationToken);
}

public static class StaffPayMessages
{
    public const string NotConfigured = "اول تاریخ شروع محاسبه را در صفحهٔ «نرخ‌های حقوق» ذخیره کنید";
}
