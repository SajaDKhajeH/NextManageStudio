using System.Globalization;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Finance.Queries;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Contracts;

/// <summary>همه مقدارهای خام یک پروژه برای قرارداد (کلید کاتالوگ → متن خام) + اقلام فاکتور.</summary>
public class ContractProjectData
{
    public long ProjectId { get; init; }
    public string ProjectCode { get; init; }
    public string ContractNumber { get; init; }
    public bool IsToman { get; init; }
    /// <summary>پول: عدد invariant، تاریخ: yyyy/MM/dd، ساعت: HH:mm، بقیه متن.</summary>
    public Dictionary<string, string> Values { get; } = new();
    public List<Dictionary<string, string>> Items { get; } = new();
    public List<long> ProjectTypeIds { get; } = new();
    /// <summary>قدیمی‌ترین اول.</summary>
    public List<ContractInvoiceData> Invoices { get; } = new();
}

/// <summary>داده‌های پروژه را از سامانه می‌خواند. فقط خواندنی؛ هر پرس‌وجو با فیلتر tenant همان درخواست.</summary>
public class ContractValueResolver(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser, ISender mediator)
{
    private static string D(decimal v) => v.ToString(CultureInfo.InvariantCulture);

    public async Task<ContractProjectData> LoadAsync(long? projectId, string projectCode, CancellationToken ct)
    {
        var q = uow.Projects.AsNoTracking()
            .Include(x => x.Family).ThenInclude(x => x.Father)
            .Include(x => x.Family).ThenInclude(x => x.Mother)
            .Include(x => x.Family).ThenInclude(x => x.Children)
            .Include(x => x.ProjectProjectTypes).ThenInclude(x => x.ProjectType)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Location)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Hall)
            .Include(x => x.Invoices).ThenInclude(x => x.InvoiceDetails).ThenInclude(x => x.Product)
            .AsQueryable();
        var project = projectId is { } id
            ? await q.FirstOrDefaultAsync(x => x.Id == id, ct)
            : await q.FirstOrDefaultAsync(x => x.Code == projectCode, ct);
        if (project is null) return null;

        var tenantId = tenantService.CurrentTenant.TenantId;
        var data = new ContractProjectData
        {
            ProjectId = project.Id,
            ProjectCode = project.Code,
            ContractNumber = project.ContractNumber,
            IsToman = await uow.Settings.AsNoTracking().Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
                .Select(x => x.Value).SingleOrDefaultAsync(ct) == "1"
        };
        var v = data.Values;

        // studio
        var studioName = await uow.Settings.AsNoTracking().Where(x => x.TenantId == tenantId && x.Key == SettingKeys.StudioName)
            .Select(x => x.Value).SingleOrDefaultAsync(ct);
        var tenant = await uow.Tenants.AsNoTracking().Where(x => x.Id == tenantId).Select(x => new { x.BusinessName, x.Address, x.Tel, x.Mobile }).SingleOrDefaultAsync(ct);
        v["studio.name"] = Pick(studioName, tenant?.BusinessName);
        v["studio.address"] = tenant?.Address;
        v["studio.phone"] = Pick(tenant?.Tel, tenant?.Mobile);

        // people (groom = «آقا» block = father, bride = «خانم» block = mother)
        var family = project.Family;
        Person("groom", family?.Father, family);
        Person("father", family?.Father, family);
        Person("bride", family?.Mother, family);
        Person("mother", family?.Mother, family);
        var child = family?.Children?.Where(c => !c.Deleted).OrderBy(c => c.Id).FirstOrDefault();
        if (child != null)
        {
            v["child.fullName"] = Families.Commands.Shared.ChildNames.FullName(child.FirstName, child.LastName, family.Father?.LastName);
            v["child.birthDate"] = child.BirthDate;
            v["child.age"] = Age(child.BirthDateMiladi);
        }
        v["children.names"] = family?.Children == null ? null : string.Join("، ", family.Children.Where(c => !c.Deleted).Select(c => c.FirstName));
        v["customer.title"] = family?.Title;

        // project
        v["project.code"] = project.Code;
        v["project.title"] = project.Title;
        v["project.types"] = string.Join("، ", project.ProjectProjectTypes.Select(x => x.ProjectType?.Title).Where(t => t != null));
        data.ProjectTypeIds.AddRange(project.ProjectProjectTypes.Select(x => x.ProjectTypeId));
        var pc = new PersianCalendar();
        v["project.date"] = $"{pc.GetYear(project.CreationTime):0000}/{pc.GetMonth(project.CreationTime):00}/{pc.GetDayOfMonth(project.CreationTime):00}";

        // sessions: the first project time is the main one; formality = a time whose location/hall title says so
        var times = project.ProjectTimes.Where(t => !t.Deleted).OrderBy(t => t.Date).ThenBy(t => t.Time).ToList();
        var main = times.FirstOrDefault();
        if (main != null)
        {
            v["session.main.date"] = main.Date;
            v["session.main.startTime"] = main.Time?.ToString(@"hh\:mm");
            v["session.main.endTime"] = main.Time != null && main.Duration is > 0 ? main.Time.Value.Add(TimeSpan.FromMinutes(main.Duration.Value)).ToString(@"hh\:mm") : null;
            v["session.main.location"] = main.Location?.Title;
            v["session.main.hall"] = main.Hall?.Title;
        }
        var formality = times.FirstOrDefault(t => (t.Location?.Title ?? "").Contains("فرمالیته") || (t.Hall?.Title ?? "").Contains("فرمالیته"));
        if (formality != null)
        {
            v["session.formality.date"] = formality.Date;
            v["session.formality.location"] = formality.Location?.Title;
        }

        // invoices and money
        var invoices = project.Invoices.Where(i => !i.Deleted && !i.IsArchive).ToList();
        foreach (var d in invoices.SelectMany(i => i.InvoiceDetails ?? []).Where(d => !d.Deleted))
            data.Items.Add(new Dictionary<string, string>
            {
                ["title"] = d.Product?.Title, ["count"] = d.Count.ToString(CultureInfo.InvariantCulture),
                ["price"] = D(d.Price), ["total"] = D(d.SumPrice), ["desc"] = d.Description
            });
        v["invoice.tax"] = D(invoices.Sum(i => i.TaxPrice));
        data.Invoices.AddRange(invoices.OrderBy(i => i.DateMiladi).ThenBy(i => i.InvoiceNumber).Select(i => new ContractInvoiceData
        {
            Number = i.InvoiceNumber, Date = i.Date, Sum = i.SumPrice, Discount = i.SumDiscount, Tax = i.TaxPrice,
            Lines = (i.InvoiceDetails ?? []).Where(d => !d.Deleted).OrderBy(d => d.Id).Select(d => new ContractInvoiceLine
            {
                Title = d.Product?.Title, Count = d.Count, UnitPrice = d.Price, Total = d.SumPrice, Description = d.Description
            }).ToList()
        }));
        var summary = await mediator.Send(new GetProjectSummaryQuery { ProjectId = project.Id }, ct);
        if (summary.Success)
        {
            v["invoice.total"] = D(summary.Data.InvoicesTotal);
            v["invoice.discount"] = D(summary.Data.Discount);
            v["invoice.payable"] = D(summary.Data.Payable);
            v["finance.paid"] = D(summary.Data.Paid);
            v["finance.balance"] = D(summary.Data.Balance);
        }
        v["finance.payTypes"] = string.Join("، ", (await uow.Transactions.AsNoTracking()
            .Where(t => t.ProjectId == project.Id && t.BesPrice > 0 && t.PayType != null)
            .Select(t => t.PayType.Title).Distinct().ToListAsync(ct)));
        var cheques = await uow.Cheques.AsNoTracking()
            .Where(c => c.ProjectId == project.Id && (c.Status == ChequeStatuses.Pending || c.Status == ChequeStatuses.Cleared))
            .OrderBy(c => c.DueDate).Select(c => c.DueDate).ToListAsync(ct);
        v["finance.cheques"] = cheques.Count == 0 ? null
            : $"{ContractFormatter.ToPersianDigits(cheques.Count.ToString())} چک به سررسید " + string.Join("، ", cheques.Select(d => ContractFormatter.Date(d, "") ?? d));

        // tags
        foreach (var g in await uow.FamilyTags.AsNoTracking().Where(t => t.FamilyId == project.FamilyId)
                     .Select(t => new { t.Tag.GroupId, t.Tag.Title }).ToListAsync(ct))
            Append(v, ContractFieldCatalog.TagFamilyPrefix + g.GroupId, g.Title);
        foreach (var g in await uow.ProjectTags.AsNoTracking().Where(t => t.ProjectId == project.Id)
                     .Select(t => new { t.Tag.GroupId, t.Tag.Title }).ToListAsync(ct))
            Append(v, ContractFieldCatalog.TagProjectPrefix + g.GroupId, g.Title);

        v["today"] = ContractFormatter.TodayJalali();
        v["user.fullName"] = await currentUser.GetFullNameAsync(ct);
        return data;

        void Person(string prefix, Domain.Entities.Person p, Domain.Entities.Family f)
        {
            if (p != null)
            {
                v[prefix + ".fullName"] = $"{p.FirstName} {p.LastName}".Trim();
                v[prefix + ".mobile"] = p.Mobile;
                v[prefix + ".birthDate"] = p.BirthDate;
            }
            v[prefix + ".phone"] = f?.Tel;
            v[prefix + ".address"] = f?.Address;
        }
    }

    private static string Pick(string a, string b) => string.IsNullOrWhiteSpace(a) ? b : a;

    private static void Append(Dictionary<string, string> v, string key, string title)
        => v[key] = v.TryGetValue(key, out var old) && !string.IsNullOrEmpty(old) ? old + "، " + title : title;

    private static string Age(DateTime? birth)
    {
        if (birth is null) return null;
        var now = DateTime.UtcNow;
        var months = (now.Year - birth.Value.Year) * 12 + now.Month - birth.Value.Month - (now.Day < birth.Value.Day ? 1 : 0);
        if (months < 0) return null;
        return months < 24
            ? ContractFormatter.ToPersianDigits(months.ToString()) + " ماه"
            : ContractFormatter.ToPersianDigits((months / 12).ToString()) + " سال";
    }
}
