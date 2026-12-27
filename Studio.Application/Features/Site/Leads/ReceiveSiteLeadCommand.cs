using FluentValidation;
using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Families;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Leads;

/// <summary>
/// A request from the studio's own website (<c>POST api/site/leads</c>, the studio's API key): it becomes a customer, unless one
/// has the mobile already, and an open follow-up case due today with a person in charge.
/// </summary>
public class ReceiveSiteLeadCommand : IRequest<Result<SiteLeadDto>>
{
    /// <summary>The website's id of the request. The same one again is the same request.</summary>
    public Guid Id { get; set; }
    public string ReferenceCode { get; set; }
    /// <summary><c>Samples</c> or <c>Consultation</c>; another value is shown as it is.</summary>
    public string Kind { get; set; }
    /// <summary><c>Site</c>, <c>Phone</c>, <c>InPerson</c> or <c>SocialNetwork</c>; another value is shown as it is.</summary>
    public string Source { get; set; }
    public string FullName { get; set; }
    public string Mobile { get; set; }
    public string Service { get; set; }
    /// <summary>What the visitor typed, not a date.</summary>
    public string EventDate { get; set; }
    public string City { get; set; }
    public string Message { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
}

/// <param name="Id">The follow-up case; the website shows it next to its request.</param>
public sealed record SiteLeadDto(long Id);

public class ReceiveSiteLeadCommandValidator : AbstractValidator<ReceiveSiteLeadCommand>
{
    public ReceiveSiteLeadCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("id is required");
        RuleFor(x => x.FullName).Must(x => SiteLeadText.Line(x, SiteLeadText.NamePartMaxLength).Length > 0).WithMessage("fullName is required");
        RuleFor(x => x.Mobile).Must(x => x.NormalizeMobile() is not null).WithMessage("mobile is not a mobile number");
    }
}

public class ReceiveSiteLeadCommandHandler(
    IStudioUnitOfWork uow, ICurrentTenantService tenantService, TimeProvider time, ILogger<ReceiveSiteLeadCommandHandler> logger)
    : IRequestHandler<ReceiveSiteLeadCommand, Result<SiteLeadDto>>
{
    public const string TrackTypeTitle = "درخواست از وب‌سایت";
    public const string NobodyInCharge = "no active staff member can take the request";

    public async Task<Result<SiteLeadDto>> Handle(ReceiveSiteLeadCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var mobile = FamilyMobileGuard.Normalize(request.Mobile);

        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            // One request at a time for a studio: the same one sent twice at once, and the first use of the case type.
            await uow.AcquireExclusiveLockAsync($"site-leads:{tenantId}", tct);
            var known = await uow.SiteLeads.AsNoTracking().Where(x => x.LeadId == request.Id)
                .Select(x => (long?)x.TrackId).FirstOrDefaultAsync(tct);
            if (known is { } caseId)
                return Result<SiteLeadDto>.Ok(new SiteLeadDto(caseId));

            if (await FindAssigneeAsync(tct) is not { } assigneeId)
            {
                logger.LogError("Website request {LeadId} of tenant {TenantId} was refused: nobody can be put in charge", request.Id, tenantId);
                return Result<SiteLeadDto>.Conflict(NobodyInCharge);
            }

            await FamilyMobileGuard.LockAsync(uow, tenantService, tct, mobile);
            var nowUtc = time.GetUtcNow().UtcDateTime;
            var now = AlertTime.ToTehran(nowUtc);
            var type = await GetTrackTypeAsync(tenantId, assigneeId, tct);
            var familyId = await FindFamilyAsync(mobile, tct);
            var track = new Track { Type = type, CreatedById = assigneeId, CreationTime = DateTime.Now };
            if (familyId is { } existing)
                track.FamilyId = existing; // never edited from here: the mobile is not proven
            else
                track.Family = NewFamily(request, mobile, assigneeId);
            track.Details.Add(new TrackDetail
            {
                Desc = SiteLeadText.Describe(request, mobile),
                Date = now.ToShamsi(),
                MiladiDate = now.Date,
                Time = now.ToString("HH:mm"),
                NextDate = now.ToShamsi(),
                NextMiladiDate = now.Date,
                NextTime = now.ToString("HH:mm"),
                NextTrackById = assigneeId,
                CreatedById = assigneeId,
                CreationTime = DateTime.Now
            });
            uow.Tracks.Add(track);
            var saved = await uow.SaveChangesAsync(tct);
            if (!saved.Success)
                return saved.Failed<SiteLeadDto>();

            uow.SiteLeads.Add(new SiteLead
            {
                TenantId = tenantId,
                LeadId = request.Id,
                ReferenceCode = SiteLeadText.Line(request.ReferenceCode, SiteLead.ReferenceCodeMaxLength),
                FamilyId = track.FamilyId,
                TrackId = track.Id,
                CreatedUtc = nowUtc
            });
            await SaveTrackTypeAsync(tenantId, type.Id, tct);
            saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result<SiteLeadDto>.Ok(new SiteLeadDto(track.Id)) : saved.Failed<SiteLeadDto>();
        }, ct);
    }

    /// <summary>
    /// The person of the setting, otherwise the studio's first active secretary, otherwise its first active admin. They are also the
    /// creator of the rows: the lists join the creator within the studio, so a case of the system user would not be shown.
    /// </summary>
    private async Task<long?> FindAssigneeAsync(CancellationToken ct)
    {
        if (await ReadIdAsync(SettingKeys.WebsiteLeadAssigneeUserId, ct) is { } chosen && await uow.Users.AnyAsync(x => x.Id == chosen && x.Active, ct))
            return chosen;
        return await FirstOfAsync(Domain.Enums.Roles.Secretary) ?? await FirstOfAsync(Domain.Enums.Roles.Admin);

        Task<long?> FirstOfAsync(Domain.Enums.Roles role) => uow.UserRoles.AsNoTracking()
            .Where(x => x.Active && x.RoleId == (byte)role && x.User.Active)
            .OrderBy(x => x.UserId).Select(x => (long?)x.UserId).FirstOrDefaultAsync(ct);
    }

    /// <summary>Kept by id, because staff may rename the type; made at the first request.</summary>
    private async Task<Item> GetTrackTypeAsync(int tenantId, long creatorId, CancellationToken ct)
    {
        var types = uow.Items.Where(x => x.CategoryId == (short)Categories.TrackType);
        if (await ReadIdAsync(SettingKeys.WebsiteLeadTrackTypeId, ct) is { } id && await types.FirstOrDefaultAsync(x => x.Id == id, ct) is { } kept)
            return kept;
        return await types.OrderBy(x => x.Id).FirstOrDefaultAsync(x => x.Title == TrackTypeTitle, ct)
            ?? new Item(TrackTypeTitle) { TenantId = tenantId, CategoryId = (short)Categories.TrackType, Active = true, CreatedById = creatorId, CreationTime = DateTime.Now };
    }

    private async Task SaveTrackTypeAsync(int tenantId, long typeId, CancellationToken ct)
    {
        var value = typeId.ToString();
        var setting = await uow.Settings.FirstOrDefaultAsync(x => x.Key == SettingKeys.WebsiteLeadTrackTypeId, ct);
        if (setting is null)
            uow.Settings.Add(new Setting { TenantId = tenantId, Key = SettingKeys.WebsiteLeadTrackTypeId, Value = value });
        else
            setting.Value = value;
    }

    private async Task<long?> ReadIdAsync(string key, CancellationToken ct)
        => long.TryParse(await uow.Settings.AsNoTracking().Where(x => x.Key == key).Select(x => x.Value).FirstOrDefaultAsync(ct), out var id) ? id : null;

    /// <summary>The oldest family, when old data has several with this mobile.</summary>
    private Task<long?> FindFamilyAsync(string mobile, CancellationToken ct)
        => uow.Families.AsNoTracking().Where(x => x.Father.Mobile == mobile || x.Mother.Mobile == mobile)
            .OrderBy(x => x.Id).Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);

    /// <summary>
    /// The website does not ask whether the customer is a woman or a man; as in the public booking, the person is entered as the
    /// mother. No welcome SMS: the website has told the customer already, and staff have not spoken to them yet.
    /// </summary>
    private static Family NewFamily(ReceiveSiteLeadCommand request, string mobile, long creatorId)
    {
        var (firstName, lastName) = SiteLeadText.SplitName(request.FullName);
        return new Family
        {
            Title = lastName == "-" ? firstName : $"{firstName} {lastName}",
            Active = true,
            Address = "",
            CreatedById = creatorId,
            CreationTime = DateTime.Now,
            Mother = new Person
            {
                FirstName = firstName,
                LastName = lastName,
                Gender = Gender.Female,
                Mobile = mobile,
                CreatedById = creatorId,
                CreationTime = DateTime.Now
            }
        };
    }
}
