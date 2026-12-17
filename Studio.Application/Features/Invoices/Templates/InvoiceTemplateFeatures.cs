using System.Globalization;
using System.Text.Json;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Contracts;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Entities.Invoices;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Invoices.Templates;

#region DTOs

public class InvoiceTemplateDto
{
    public string PaperSize { get; set; }
    public string Orientation { get; set; }
    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    public InvoiceLayout Layout { get; set; }
    /// <summary>Changes with every save; the browser uses it to cache the image.</summary>
    public string Version { get; set; }
}

public class InvoiceTemplateStateDto
{
    public bool Exists { get; set; }
    public InvoiceTemplateDto Template { get; set; }
}

public class InvoicePrintItemDto
{
    public string Title { get; set; }
    public int Qty { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class InvoicePrintDataDto
{
    public int InvoiceNumber { get; set; }
    public bool IsToman { get; set; }
    /// <summary>Field key → raw value: money is an invariant number in the studio's unit, dates are yyyy/MM/dd.</summary>
    public Dictionary<string, string> Values { get; set; } = new();
    /// <summary>The payable amount in words, per unit, so each field can choose ریال or تومان.</summary>
    public string TotalWordsToman { get; set; }
    public string TotalWordsRial { get; set; }
    public List<InvoicePrintItemDto> Items { get; set; } = new();
}

public class InvoiceTemplateImageDto
{
    public byte[] Content { get; set; }
    public string ContentType { get; set; }
}

#endregion

#region Queries

public record GetInvoiceTemplateFieldsQuery : IRequest<Result<List<ContractFieldDto>>>;

public class GetInvoiceTemplateFieldsHandler : IRequestHandler<GetInvoiceTemplateFieldsQuery, Result<List<ContractFieldDto>>>
{
    public Task<Result<List<ContractFieldDto>>> Handle(GetInvoiceTemplateFieldsQuery request, CancellationToken ct)
        => Task.FromResult(Result<List<ContractFieldDto>>.Ok(InvoiceTemplateRules.Fields.ToList()));
}

/// <summary>"No template" is a successful answer (<c>Exists=false</c>), so the client can tell it from a failure.</summary>
public record GetInvoiceTemplateQuery : IRequest<Result<InvoiceTemplateStateDto>>;

public class GetInvoiceTemplateHandler(IStudioUnitOfWork uow) : IRequestHandler<GetInvoiceTemplateQuery, Result<InvoiceTemplateStateDto>>
{
    public async Task<Result<InvoiceTemplateStateDto>> Handle(GetInvoiceTemplateQuery request, CancellationToken ct)
    {
        var t = await uow.InvoiceTemplates.AsNoTracking()
            .Select(x => new { x.PaperSize, x.Orientation, x.ImageWidth, x.ImageHeight, x.LayoutJson, Changed = x.ModifiedTime ?? x.CreationTime })
            .FirstOrDefaultAsync(ct);
        if (t is null) return Result<InvoiceTemplateStateDto>.Ok(new InvoiceTemplateStateDto { Exists = false });

        return Result<InvoiceTemplateStateDto>.Ok(new InvoiceTemplateStateDto
        {
            Exists = true,
            Template = new InvoiceTemplateDto
            {
                PaperSize = t.PaperSize, Orientation = t.Orientation, ImageWidth = t.ImageWidth, ImageHeight = t.ImageHeight,
                Layout = JsonSerializer.Deserialize<InvoiceLayout>(t.LayoutJson, ContractJson.Options),
                Version = t.Changed.Ticks.ToString(CultureInfo.InvariantCulture)
            }
        });
    }
}

public record GetInvoiceTemplateImageQuery : IRequest<Result<InvoiceTemplateImageDto>>;

public class GetInvoiceTemplateImageHandler(IStudioUnitOfWork uow) : IRequestHandler<GetInvoiceTemplateImageQuery, Result<InvoiceTemplateImageDto>>
{
    public async Task<Result<InvoiceTemplateImageDto>> Handle(GetInvoiceTemplateImageQuery request, CancellationToken ct)
    {
        var image = await uow.InvoiceTemplates.AsNoTracking()
            .Select(x => new InvoiceTemplateImageDto { Content = x.ImageData, ContentType = x.ContentType })
            .FirstOrDefaultAsync(ct);
        return image is null
            ? Result<InvoiceTemplateImageDto>.NotFound("قالب فاکتور تعریف نشده است")
            : Result<InvoiceTemplateImageDto>.Ok(image);
    }
}

public record GetInvoiceTemplatePrintDataQuery(long InvoiceId) : IRequest<Result<InvoicePrintDataDto>>;

public class GetInvoiceTemplatePrintDataHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetInvoiceTemplatePrintDataQuery, Result<InvoicePrintDataDto>>
{
    private static string D(decimal v) => v.ToString(CultureInfo.InvariantCulture);
    private static string Pick(string a, string b) => string.IsNullOrWhiteSpace(a) ? b : a;

    public async Task<Result<InvoicePrintDataDto>> Handle(GetInvoiceTemplatePrintDataQuery request, CancellationToken ct)
    {
        var invoice = await uow.Invoices.AsNoTracking()
            .Include(x => x.Family).ThenInclude(x => x.Father)
            .Include(x => x.Family).ThenInclude(x => x.Mother)
            .Include(x => x.Family).ThenInclude(x => x.Children)
            .Include(x => x.Project).ThenInclude(x => x.ProjectProjectTypes).ThenInclude(x => x.ProjectType)
            .Include(x => x.Project).ThenInclude(x => x.ProjectTimes)
            .Include(x => x.InvoiceDetails).ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == request.InvoiceId, ct);
        if (invoice is null) return Result<InvoicePrintDataDto>.NotFound("فاکتور یافت نشد");

        var tenantId = tenantService.CurrentTenant.TenantId;
        var settings = await uow.Settings.AsNoTracking()
            .Where(x => x.TenantId == tenantId && (x.Key == SettingKeys.IsToman || x.Key == SettingKeys.StudioName))
            .Select(x => new { x.Key, x.Value }).ToListAsync(ct);
        var tenant = await uow.Tenants.AsNoTracking().Where(x => x.Id == tenantId)
            .Select(x => new { x.BusinessName, x.Address, x.Tel, x.Mobile }).SingleOrDefaultAsync(ct);

        var data = new InvoicePrintDataDto
        {
            InvoiceNumber = invoice.InvoiceNumber,
            IsToman = settings.FirstOrDefault(x => x.Key == SettingKeys.IsToman)?.Value == "1"
        };
        var v = data.Values;
        v["studio.name"] = Pick(settings.FirstOrDefault(x => x.Key == SettingKeys.StudioName)?.Value, tenant?.BusinessName);
        v["studio.address"] = tenant?.Address;
        v["studio.phone"] = Pick(tenant?.Tel, tenant?.Mobile);

        v["invoice.number"] = invoice.InvoiceNumber.ToString(CultureInfo.InvariantCulture);
        v["invoice.date"] = invoice.Date;
        v["invoice.notes"] = invoice.Description;

        var family = invoice.Family;
        v["customer.title"] = family?.Title;
        v["customer.phone"] = family?.Tel;
        v["customer.address"] = family?.Address;
        if (family?.Father is { } father)
        {
            v["father.fullName"] = $"{father.FirstName} {father.LastName}".Trim();
            v["father.mobile"] = father.Mobile;
        }
        if (family?.Mother is { } mother)
        {
            v["mother.fullName"] = $"{mother.FirstName} {mother.LastName}".Trim();
            v["mother.mobile"] = mother.Mobile;
        }
        if (family?.Children != null)
            v["children.names"] = string.Join("، ", family.Children.Where(c => !c.Deleted).Select(c => c.FirstName));

        if (family != null)
        {
            var tags = await uow.FamilyTags.AsNoTracking().Where(t => t.FamilyId == family.Id)
                .Select(t => new { t.Tag.GroupId, t.Tag.Title }).ToListAsync(ct);
            foreach (var group in tags.GroupBy(t => t.GroupId))
                v[ContractFieldCatalog.TagFamilyPrefix + group.Key] = string.Join("، ", group.Select(t => t.Title));
        }

        if (invoice.Project is { } project)
        {
            v["project.title"] = project.Title;
            v["project.code"] = project.Code;
            v["project.types"] = string.Join("، ", project.ProjectProjectTypes.Select(x => x.ProjectType?.Title).Where(x => x != null));
            var pc = new PersianCalendar();
            v["project.date"] = $"{pc.GetYear(project.CreationTime):0000}/{pc.GetMonth(project.CreationTime):00}/{pc.GetDayOfMonth(project.CreationTime):00}";
            v["session.main.date"] = project.ProjectTimes.Where(t => !t.Deleted).OrderBy(t => t.Date).ThenBy(t => t.Time).FirstOrDefault()?.Date;
        }

        v["invoice.subtotal"] = D(invoice.SumPrice);
        v["invoice.discount"] = D(invoice.SumDiscount);
        v["invoice.tax"] = D(invoice.TaxPrice);
        v["invoice.payable"] = D(invoice.FinalPrice);

        // Paid / remaining of this invoice, from the same ledger the project page shows.
        var ledger = await FamilyLedgerReader.LoadAsync(uow, invoice.FamilyId, ct, withProjects: false);
        if (ledger.Invoice(invoice.Id) is { } entry)
        {
            v["finance.paid"] = D(entry.Paid);
            v["finance.balance"] = D(entry.Balance);
        }

        var payable = (long)Math.Round(invoice.FinalPrice, 0, MidpointRounding.AwayFromZero);
        data.TotalWordsToman = ContractFormatter.NumberToWords(data.IsToman ? payable : payable / 10) + " تومان";
        data.TotalWordsRial = ContractFormatter.NumberToWords(data.IsToman ? payable * 10 : payable) + " ریال";

        data.Items = (invoice.InvoiceDetails ?? []).Where(d => !d.Deleted).OrderBy(d => d.Id).Select(d => new InvoicePrintItemDto
        {
            Title = string.Join(" — ", new[] { d.Product?.Title, d.Description }.Where(s => !string.IsNullOrWhiteSpace(s))),
            Qty = d.Count, Price = d.Price, Total = d.SumPrice
        }).ToList();

        return Result<InvoicePrintDataDto>.Ok(data);
    }
}

#endregion

#region Save

/// <summary>Creates or replaces the studio's one template. Without <c>ImageBase64</c> the stored image is kept.</summary>
public class SaveInvoiceTemplateCommand : IRequest<Result>
{
    public string ImageBase64 { get; set; }
    public string PaperSize { get; set; }
    public string Orientation { get; set; }
    public InvoiceLayout Layout { get; set; }
}

public class SaveInvoiceTemplateHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService) : IRequestHandler<SaveInvoiceTemplateCommand, Result>
{
    public async Task<Result> Handle(SaveInvoiceTemplateCommand r, CancellationToken ct)
    {
        if (!InvoiceTemplateRules.PaperSizes.Contains(r.PaperSize) || !InvoiceTemplateRules.Orientations.Contains(r.Orientation))
            return Result.Invalid("اندازه کاغذ را انتخاب کنید");
        if (InvoiceTemplateRules.Validate(r.Layout) is { } error) return Result.Invalid(error);

        byte[] image = null;
        string contentType = null;
        int width = 0, height = 0;
        if (!string.IsNullOrEmpty(r.ImageBase64))
        {
            const string tooBig = "حجم تصویر بیشتر از ۸ مگابایت است؛ آن را با فرمت JPG و کیفیت حدود ۹۰ ذخیره کنید";
            if (r.ImageBase64.Length > InvoiceTemplateRules.MaxImageBytes / 3 * 4 + 8) return Result.Invalid(tooBig);
            try { image = Convert.FromBase64String(r.ImageBase64); }
            catch (FormatException) { return Result.Invalid("فایل ارسال‌شده معتبر نیست"); }
            if (image.Length > InvoiceTemplateRules.MaxImageBytes) return Result.Invalid(tooBig);
            if (!InvoiceTemplateRules.TryReadImage(image, out contentType, out width, out height))
                return Result.Invalid("فقط تصویر JPG یا PNG پذیرفته می‌شود");
            if (width > 10000 || height > 10000) return Result.Invalid("ابعاد تصویر بیش از حد بزرگ است (حداکثر ۱۰٬۰۰۰ پیکسل)");
        }

        // A removed template is a soft-deleted row that still holds the studio's unique slot, so it is revived.
        // IgnoreQueryFilters drops the tenant filter too: the TenantId predicate is what keeps studios apart.
        var tenantId = tenantService.CurrentTenant.TenantId;
        var template = await uow.InvoiceTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);
        if ((template is null || template.Deleted) && image is null)
            return Result.Invalid("ابتدا تصویر طرح فاکتور را بارگذاری کنید");
        if (template is null)
        {
            template = new InvoiceTemplate();
            uow.InvoiceTemplates.Add(template);
        }
        else
        {
            template.ModifiedTime = DateTime.UtcNow;
            template.Deleted = false;
            template.DeletedById = null;
            template.DeletedTime = null;
        }

        if (image != null)
        {
            template.ImageData = image;
            template.ContentType = contentType;
            template.ImageWidth = width;
            template.ImageHeight = height;
        }
        template.PaperSize = r.PaperSize;
        template.Orientation = r.Orientation;
        template.LayoutJson = JsonSerializer.Serialize(r.Layout, ContractJson.Options);
        return await uow.SaveChangesAsync(ct);
    }
}

/// <summary>Removes the studio's template, so invoices print with the standard page again.</summary>
public record DeleteInvoiceTemplateCommand : IRequest<Result>;

public class DeleteInvoiceTemplateHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteInvoiceTemplateCommand, Result>
{
    public async Task<Result> Handle(DeleteInvoiceTemplateCommand request, CancellationToken ct)
    {
        var template = await uow.InvoiceTemplates.FirstOrDefaultAsync(ct);
        if (template is null) return Result.NotFound("قالب فاکتور تعریف نشده است");
        uow.InvoiceTemplates.Remove(template);
        return await uow.SaveChangesAsync(ct);
    }
}

#endregion
