using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Contracts;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Contracts;

public class ContractAvailabilityDto
{
    public bool HasActive { get; set; }
    public bool AllTypes { get; set; }
    public List<long> ProjectTypeIds { get; set; } = new();
    public List<string> ProjectTypeTitles { get; set; } = new();
}

public class ContractTemplateChoiceDto { public long Id { get; set; } public string Title { get; set; } public int VersionNo { get; set; } }

public class ContractManualFieldDto
{
    public string Tag { get; set; }
    public string Label { get; set; }
    public string Value { get; set; }
    public string DefaultValue { get; set; }
    public bool Multiline { get; set; }
}

public class ContractManualFieldsDto
{
    public List<ContractManualFieldDto> Fields { get; set; } = new();
    public List<string> MissingData { get; set; } = new();
}

public class ContractRenderedDto { public long PrintId { get; set; } public string FileName { get; set; } }

public class ContractManualValueDto { public string Tag { get; set; } public string Value { get; set; } }

#region Availability / TemplatesForProject

public record GetContractAvailabilityQuery : IRequest<Result<ContractAvailabilityDto>>;

public class GetContractAvailabilityHandler(IStudioUnitOfWork uow) : IRequestHandler<GetContractAvailabilityQuery, Result<ContractAvailabilityDto>>
{
    public async Task<Result<ContractAvailabilityDto>> Handle(GetContractAvailabilityQuery request, CancellationToken ct)
    {
        var active = await uow.ContractTemplates.AsNoTracking().Where(x => x.IsActive && x.CurrentVersionId != null)
            .Select(x => new { Types = x.ProjectTypes.Select(p => new { p.ProjectTypeId, p.ProjectType.Title }).ToList() }).ToListAsync(ct);
        var dto = new ContractAvailabilityDto { HasActive = active.Count > 0, AllTypes = active.Any(a => a.Types.Count == 0) };
        var types = active.SelectMany(a => a.Types).DistinctBy(t => t.ProjectTypeId).ToList();
        dto.ProjectTypeIds = types.Select(t => t.ProjectTypeId).ToList();
        dto.ProjectTypeTitles = types.Select(t => t.Title).ToList();
        return Result<ContractAvailabilityDto>.Ok(dto);
    }
}

public record GetContractTemplatesForProjectQuery(long ProjectId) : IRequest<Result<List<ContractTemplateChoiceDto>>>;

public class GetContractTemplatesForProjectHandler(IStudioUnitOfWork uow) : IRequestHandler<GetContractTemplatesForProjectQuery, Result<List<ContractTemplateChoiceDto>>>
{
    public async Task<Result<List<ContractTemplateChoiceDto>>> Handle(GetContractTemplatesForProjectQuery r, CancellationToken ct)
    {
        if (!await uow.Projects.AnyAsync(x => x.Id == r.ProjectId, ct)) return Result<List<ContractTemplateChoiceDto>>.NotFound("پروژه یافت نشد");
        var projectTypes = await uow.ProjectProjectTypes.AsNoTracking().Where(x => x.ProjectId == r.ProjectId).Select(x => x.ProjectTypeId).ToListAsync(ct);
        var list = await uow.ContractTemplates.AsNoTracking()
            .Where(x => x.IsActive && x.CurrentVersionId != null && (!x.ProjectTypes.Any() || x.ProjectTypes.Any(p => projectTypes.Contains(p.ProjectTypeId))))
            .OrderBy(x => x.Title)
            .Select(x => new ContractTemplateChoiceDto { Id = x.Id, Title = x.Title, VersionNo = x.CurrentVersion.VersionNo }).ToListAsync(ct);
        return Result<List<ContractTemplateChoiceDto>>.Ok(list);
    }
}

#endregion

#region ManualFields

public record GetContractManualFieldsQuery(long ProjectId, long TemplateId) : IRequest<Result<ContractManualFieldsDto>>;

public class GetContractManualFieldsHandler(IStudioUnitOfWork uow, ContractValueResolver resolver) : IRequestHandler<GetContractManualFieldsQuery, Result<ContractManualFieldsDto>>
{
    public async Task<Result<ContractManualFieldsDto>> Handle(GetContractManualFieldsQuery r, CancellationToken ct)
    {
        var versionId = await uow.ContractTemplates.AsNoTracking().Where(x => x.Id == r.TemplateId).Select(x => x.CurrentVersionId).SingleOrDefaultAsync(ct);
        if (versionId is null) return Result<ContractManualFieldsDto>.NotFound("قالب یافت نشد");
        var data = await resolver.LoadAsync(r.ProjectId, null, ct);
        if (data is null) return Result<ContractManualFieldsDto>.NotFound("پروژه یافت نشد");

        var fields = await uow.ContractTemplateFields.AsNoTracking().Where(f => f.VersionId == versionId).ToListAsync(ct);
        var saved = await uow.ContractManualValues.AsNoTracking().Where(x => x.ProjectId == r.ProjectId).ToDictionaryAsync(x => x.Tag, x => x.Value, ct);
        var dto = new ContractManualFieldsDto();
        foreach (var f in fields.Where(f => f.Mode == "manual").DistinctBy(f => f.ManualTag))
            dto.Fields.Add(new ContractManualFieldDto
            {
                Tag = f.ManualTag, Label = f.ManualLabel, Value = saved.GetValueOrDefault(f.ManualTag),
                DefaultValue = f.ManualDefault, Multiline = f.Multiline
            });
        foreach (var f in fields.Where(f => f.Mode == "field" && f.FieldKey != null).DistinctBy(f => f.FieldKey))
        {
            var key = f.FieldKey;
            if (key.StartsWith(ContractFieldCatalog.ItemCountPrefix) || key.StartsWith(ContractFieldCatalog.ItemPricePrefix)) continue;
            if (data.Values.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v)) continue;
            dto.MissingData.Add(ContractFieldCatalog.Find(key)?.Label ?? "تگ تعریف‌شده");
        }
        return Result<ContractManualFieldsDto>.Ok(dto);
    }
}

#endregion

#region Render / File

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public class RenderContractCommand : IRequest<Result<ContractRenderedDto>>
{
    public long? ProjectId { get; set; }
    public string ProjectCode { get; set; }
    public long TemplateId { get; set; }
    /// <summary>Only <c>docx</c>: the contract is an editable Word file.</summary>
    public string Format { get; set; } = "docx";
    public List<ContractManualValueDto> ManualValues { get; set; } = new();
    public bool Preview { get; set; }
}

public class RenderContractHandler(
    IStudioUnitOfWork uow, ContractValueResolver resolver, IContractDocumentEngine engine,
    ICurrentUserService currentUser, ILogger<RenderContractHandler> logger) : IRequestHandler<RenderContractCommand, Result<ContractRenderedDto>>
{
    public async Task<Result<ContractRenderedDto>> Handle(RenderContractCommand r, CancellationToken ct)
    {
        const string format = "docx";
        // A page cached from before the change still asks for pdf.
        if (!string.Equals(r.Format ?? format, format, StringComparison.OrdinalIgnoreCase))
            return Result<ContractRenderedDto>.Invalid("خروجی PDF حذف شده است؛ صفحه را دوباره بارگذاری کنید و فایل Word را دانلود کنید");
        if (r.ProjectId is null && string.IsNullOrWhiteSpace(r.ProjectCode)) return Result<ContractRenderedDto>.Invalid("پروژه مشخص نشده است");

        var template = await uow.ContractTemplates.AsNoTracking().Include(x => x.ProjectTypes).SingleOrDefaultAsync(x => x.Id == r.TemplateId, ct);
        if (template?.CurrentVersionId is null) return Result<ContractRenderedDto>.NotFound("قالب یافت نشد");
        if (!template.IsActive && !r.Preview) return Result<ContractRenderedDto>.Invalid("این قالب غیرفعال است");
        var version = await uow.ContractTemplateVersions.AsNoTracking().Include(x => x.Fields).SingleAsync(x => x.Id == template.CurrentVersionId, ct);

        var data = await resolver.LoadAsync(r.ProjectId, r.ProjectCode?.Trim(), ct);
        if (data is null) return Result<ContractRenderedDto>.NotFound("پروژه یافت نشد");
        if (!r.Preview && template.ProjectTypes.Count > 0 && !template.ProjectTypes.Any(p => data.ProjectTypeIds.Contains(p.ProjectTypeId)))
            return Result<ContractRenderedDto>.Invalid("این قالب برای نوع این پروژه تعریف نشده است");

        // Only tags that really are manual fields of this template are accepted.
        var manualTags = version.Fields.Where(f => f.Mode == "manual").Select(f => f.ManualTag).ToHashSet();
        var manual = (r.ManualValues ?? []).Where(m => m.Tag != null && manualTags.Contains(m.Tag))
            .GroupBy(m => m.Tag).ToDictionary(g => g.Key, g => Trim(g.Last().Value));

        byte[] file;
        try
        {
            file = engine.Render(version.TaggedFile, ContractRenderer.Build(data, version.Fields, manual, version.InvoicePlacement));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Contract Word generation failed for template version {VersionId}", version.Id);
            file = null;
        }
        if (file is not { Length: > 0 })
            return Result<ContractRenderedDto>.Failed("ساخت فایل Word قرارداد انجام نشد. فایل قالب را در «قالب‌های قرارداد» دوباره بارگذاری کنید و اگر خطا ماند به پشتیبانی خبر دهید");

        var fileName = ContractFileName.Build(data.ContractNumber, data.ProjectCode, data.Values.GetValueOrDefault("customer.title"), DateTime.Now.ToShamsi());
        var log = new ContractPrintLog
        {
            ProjectId = data.ProjectId, VersionId = version.Id, Format = format, IsPreview = r.Preview, FileName = fileName, FileData = file,
            ValuesJson = manual.Count == 0 ? null : JsonSerializer.Serialize(manual)
        };
        uow.ContractPrintLogs.Add(log);

        if (!r.Preview && manual.Count > 0)
        {
            var existing = await uow.ContractManualValues.Where(x => x.ProjectId == data.ProjectId && manual.Keys.Contains(x.Tag)).ToListAsync(ct);
            foreach (var (tag, value) in manual)
            {
                var row = existing.FirstOrDefault(x => x.Tag == tag);
                if (row is null)
                    uow.ContractManualValues.Add(new ContractManualValue { ProjectId = data.ProjectId, Tag = tag, Value = value, UpdatedById = currentUser.UserId, UpdatedAt = DateTime.UtcNow });
                else { row.Value = value; row.UpdatedById = currentUser.UserId; row.UpdatedAt = DateTime.UtcNow; }
            }
        }
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success) return saved.Failed<ContractRenderedDto>();
        return Result<ContractRenderedDto>.Ok(new ContractRenderedDto { PrintId = log.Id, FileName = fileName });
    }

    private static string Trim(string v) => v == null ? null : v.Length > 1000 ? v[..1000] : v;
}

public record GetContractFileQuery(long PrintId) : IRequest<Result<ContractFileDto>>;

public class GetContractFileHandler(IStudioUnitOfWork uow) : IRequestHandler<GetContractFileQuery, Result<ContractFileDto>>
{
    public async Task<Result<ContractFileDto>> Handle(GetContractFileQuery r, CancellationToken ct)
    {
        // the tenant filter on ContractPrintLog guarantees the print belongs to the caller's tenant
        var log = await uow.ContractPrintLogs.AsNoTracking().Where(x => x.Id == r.PrintId)
            .Select(x => new { x.FileData, x.Format, x.FileName }).SingleOrDefaultAsync(ct);
        if (log is null) return Result<ContractFileDto>.NotFound("فایل قرارداد یافت نشد");
        return Result<ContractFileDto>.Ok(new ContractFileDto
        {
            Content = log.FileData, FileName = log.FileName, ContentType = log.Format == "pdf" ? ContractTypes.Pdf : ContractTypes.Docx
        });
    }
}

#endregion
