using System.Text.Json;
using System.Text.Json.Serialization;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Contracts;

namespace Studio.Application.Features.Contracts;

public static class ContractJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

#region DTOs

public class ContractFieldDto
{
    public string Key { get; set; }
    public string Tag { get; set; }
    public string Label { get; set; }
    public string Group { get; set; }
    public string Type { get; set; }
    public string Example { get; set; }
}

public class ContractTemplateListItemDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public bool IsActive { get; set; }
    public List<long> ProjectTypeIds { get; set; } = new();
    public int VersionNo { get; set; }
    public string UpdatedAt { get; set; }
    public int ManualFieldCount { get; set; }
}

public class ContractMappingDto
{
    public string SlotId { get; set; }
    public string Mode { get; set; }
    public string FieldKey { get; set; }
    public string Format { get; set; }
    public string ManualLabel { get; set; }
    public string ManualDefault { get; set; }
    public bool Multiline { get; set; }
    /// <summary>table برای جدول خدمات؛ برای بقیه خالی.</summary>
    public string Kind { get; set; }
    public List<ContractColumnMapping> Columns { get; set; }
    public bool? ShowTotals { get; set; }
}

public class ContractTemplateDetailDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public bool IsActive { get; set; }
    public List<long> ProjectTypeIds { get; set; } = new();
    public int VersionNo { get; set; }
    public string FileName { get; set; }
    public ContractAnalysisResult Analysis { get; set; }
    public List<ContractMappingDto> Mappings { get; set; } = new();
}

public class ContractAnalyzeDto
{
    public string AnalysisId { get; set; }
    public List<ContractBlock> Blocks { get; set; }
    public List<ContractSlot> Slots { get; set; }
}

public class ContractSavedDto { public long Id { get; set; } public int VersionNo { get; set; } }

public class ContractFileDto { public byte[] Content { get; set; } public string ContentType { get; set; } public string FileName { get; set; } }

public static class ContractTypes
{
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Pdf = "application/pdf";
}

#endregion

#region Fields / List / Get

public record GetContractFieldsQuery : IRequest<Result<List<ContractFieldDto>>>;

public class GetContractFieldsHandler : IRequestHandler<GetContractFieldsQuery, Result<List<ContractFieldDto>>>
{
    public Task<Result<List<ContractFieldDto>>> Handle(GetContractFieldsQuery request, CancellationToken ct)
        => Task.FromResult(Result<List<ContractFieldDto>>.Ok(ContractFieldCatalog.Fields.Select(f => new ContractFieldDto
        {
            Key = f.Key, Tag = f.Tag, Label = f.Label, Group = f.Group, Type = f.Type, Example = f.Example
        }).ToList()));
}

public record ListContractTemplatesQuery : IRequest<Result<List<ContractTemplateListItemDto>>>;

public class ListContractTemplatesHandler(IStudioUnitOfWork uow) : IRequestHandler<ListContractTemplatesQuery, Result<List<ContractTemplateListItemDto>>>
{
    public async Task<Result<List<ContractTemplateListItemDto>>> Handle(ListContractTemplatesQuery request, CancellationToken ct)
    {
        var rows = await uow.ContractTemplates.AsNoTracking().OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Title, x.IsActive, Types = x.ProjectTypes.Select(t => t.ProjectTypeId).ToList(),
                VersionNo = x.CurrentVersion.VersionNo, Updated = x.ModifiedTime ?? x.CreationTime,
                Manual = x.CurrentVersion.Fields.Count(f => f.Mode == "manual")
            }).ToListAsync(ct);
        var pc = new System.Globalization.PersianCalendar();
        return Result<List<ContractTemplateListItemDto>>.Ok(rows.Select(r => new ContractTemplateListItemDto
        {
            Id = r.Id, Title = r.Title, IsActive = r.IsActive, ProjectTypeIds = r.Types, VersionNo = r.VersionNo,
            UpdatedAt = ContractFormatter.ToPersianDigits($"{pc.GetYear(r.Updated):0000}/{pc.GetMonth(r.Updated):00}/{pc.GetDayOfMonth(r.Updated):00}"),
            ManualFieldCount = r.Manual
        }).ToList());
    }
}

public record GetContractTemplateQuery(long Id) : IRequest<Result<ContractTemplateDetailDto>>;

public class GetContractTemplateHandler(IStudioUnitOfWork uow) : IRequestHandler<GetContractTemplateQuery, Result<ContractTemplateDetailDto>>
{
    public async Task<Result<ContractTemplateDetailDto>> Handle(GetContractTemplateQuery request, CancellationToken ct)
    {
        var t = await uow.ContractTemplates.AsNoTracking().Where(x => x.Id == request.Id)
            .Select(x => new
            {
                x.Id, x.Title, x.IsActive, Types = x.ProjectTypes.Select(p => p.ProjectTypeId).ToList(),
                VersionId = x.CurrentVersionId, x.CurrentVersion.VersionNo, x.CurrentVersion.FileName, x.CurrentVersion.AnalysisJson,
                x.CurrentVersion.InvoicePlacement
            }).SingleOrDefaultAsync(ct);
        if (t is null || t.VersionId is null) return Result<ContractTemplateDetailDto>.NotFound("قالب یافت نشد");
        var fields = await uow.ContractTemplateFields.AsNoTracking().Where(f => f.VersionId == t.VersionId).ToListAsync(ct);
        var analysis = JsonSerializer.Deserialize<ContractAnalysisResult>(t.AnalysisJson, ContractJson.Options);
        analysis.InvoicePlacement = t.InvoicePlacement ?? ContractInvoiceTables.PlacementEnd;
        return Result<ContractTemplateDetailDto>.Ok(new ContractTemplateDetailDto
        {
            Id = t.Id, Title = t.Title, IsActive = t.IsActive, ProjectTypeIds = t.Types, VersionNo = t.VersionNo, FileName = t.FileName,
            Analysis = analysis,
            Mappings = fields.Select(f => new ContractMappingDto
            {
                SlotId = f.SlotId, Mode = f.Mode, FieldKey = f.FieldKey, Format = f.Format,
                ManualLabel = f.ManualLabel, ManualDefault = f.ManualDefault, Multiline = f.Multiline,
                Kind = IsTable(f) ? ContractInvoiceTables.Kind : null,
                Columns = IsTable(f) ? ContractRenderer.ReadColumns(f.ColumnsJson) : null,
                ShowTotals = IsTable(f) ? f.ShowTotals : null
            }).ToList()
        });
    }

    private static bool IsTable(ContractTemplateField f) => ContractInvoiceTables.TryTableIndex(f.SlotId, out _);
}

#endregion

#region Analyze

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public record AnalyzeContractCommand(string FileName, string ContentBase64, long? TemplateId) : IRequest<Result<ContractAnalyzeDto>>;

public class AnalyzeContractHandler(IStudioUnitOfWork uow, IContractDocumentEngine engine) : IRequestHandler<AnalyzeContractCommand, Result<ContractAnalyzeDto>>
{
    public async Task<Result<ContractAnalyzeDto>> Handle(AnalyzeContractCommand request, CancellationToken ct)
    {
        var name = Path.GetFileName(request.FileName ?? "");
        if (!name.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            return Result<ContractAnalyzeDto>.Invalid("فقط فایل Word با پسوند docx پذیرفته می‌شود");
        if (string.IsNullOrWhiteSpace(request.ContentBase64) || request.ContentBase64.Length > 8_000_000)
            return Result<ContractAnalyzeDto>.Invalid("حجم فایل بیشتر از ۵ مگابایت است");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(request.ContentBase64); }
        catch (FormatException) { return Result<ContractAnalyzeDto>.Invalid("فایل ارسال‌شده معتبر نیست"); }

        var analysis = engine.Analyze(bytes);
        if (!analysis.Success) return analysis.Failed<ContractAnalyzeDto>();

        // Expired uploads go first (24h); the file stays until Save so the browser does not resend it.
        var cutoff = DateTime.UtcNow.AddHours(-24);
        var old = await uow.ContractAnalysisSessions.Where(x => x.CreationTime < cutoff).ToListAsync(ct);
        uow.ContractAnalysisSessions.RemoveRange(old);
        var session = new ContractAnalysisSession { AnalysisId = Guid.NewGuid(), FileName = name.Length > 200 ? name[^200..] : name, Content = bytes };
        uow.ContractAnalysisSessions.Add(session);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success) return saved.Failed<ContractAnalyzeDto>();

        return Result<ContractAnalyzeDto>.Ok(new ContractAnalyzeDto
        {
            AnalysisId = session.AnalysisId.ToString("N"), Blocks = analysis.Data.Blocks, Slots = analysis.Data.Slots
        });
    }
}

#endregion

#region Save / SetActive / Download

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public class SaveContractTemplateCommand : IRequest<Result<ContractSavedDto>>
{
    public long? Id { get; set; }
    public string AnalysisId { get; set; }
    public string Title { get; set; }
    public List<long> ProjectTypeIds { get; set; } = new();
    public bool IsActive { get; set; } = true;
    public List<ContractMappingDto> Mappings { get; set; } = new();
    /// <summary>table | end | none؛ خالی یعنی end.</summary>
    public string InvoicePlacement { get; set; }
}

public class SaveContractTemplateHandler(IStudioUnitOfWork uow, IContractDocumentEngine engine) : IRequestHandler<SaveContractTemplateCommand, Result<ContractSavedDto>>
{
    public async Task<Result<ContractSavedDto>> Handle(SaveContractTemplateCommand r, CancellationToken ct)
    {
        var title = r.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 120) return Result<ContractSavedDto>.Invalid("نام قالب را بنویسید (حداکثر ۱۲۰ حرف)");
        var typeIds = (r.ProjectTypeIds ?? []).Distinct().ToList();
        if (typeIds.Count > 0)
        {
            var valid = await uow.Items.AsNoTracking().CountAsync(i => typeIds.Contains(i.Id) && i.CategoryId == (short)Studio.Domain.Enums.Categories.ProjectType, ct);
            if (valid != typeIds.Count) return Result<ContractSavedDto>.Invalid("نوع پروژه انتخاب‌شده معتبر نیست");
        }

        ContractTemplate template = null;
        if (r.Id is { } tid)
        {
            template = await uow.ContractTemplates.Include(x => x.ProjectTypes).Include(x => x.CurrentVersion).SingleOrDefaultAsync(x => x.Id == tid, ct);
            if (template is null) return Result<ContractSavedDto>.NotFound("قالب یافت نشد");
        }

        byte[] original; string fileName; ContractTemplateVersion baseVersion = template?.CurrentVersion;
        if (!string.IsNullOrWhiteSpace(r.AnalysisId))
        {
            if (!Guid.TryParse(r.AnalysisId, out var aid)) return Result<ContractSavedDto>.Invalid("فایل بارگذاری‌شده منقضی شده است؛ دوباره بارگذاری کنید");
            var session = await uow.ContractAnalysisSessions.AsNoTracking().SingleOrDefaultAsync(x => x.AnalysisId == aid, ct);
            if (session is null) return Result<ContractSavedDto>.Invalid("فایل بارگذاری‌شده منقضی شده است؛ دوباره بارگذاری کنید");
            original = session.Content; fileName = session.FileName;
        }
        else if (baseVersion != null) { original = baseVersion.OriginalFile; fileName = baseVersion.FileName; }
        else return Result<ContractSavedDto>.Invalid("ابتدا فایل Word قرارداد را بارگذاری کنید");

        var analysis = engine.Analyze(original); // never trust slots from the client
        if (!analysis.Success) return analysis.Failed<ContractSavedDto>();
        var slots = analysis.Data.Slots;
        var mapBySlot = (r.Mappings ?? []).Where(m => m.SlotId != null).GroupBy(m => m.SlotId).ToDictionary(g => g.Key, g => g.Last());
        // صفحه ویرایش برای هر جدول سند می‌تواند خودش جای «table:{n}» بسازد، حتی اگر Analyze آن را جدول خدمات نشناخته باشد.
        var tableBlocks = analysis.Data.Blocks.Where(b => b.Type == ContractInvoiceTables.Kind).ToList();
        foreach (var key in mapBySlot.Keys.Where(k => slots.All(s => s.SlotId != k)).ToList())
        {
            if (!ContractInvoiceTables.TryTableIndex(key, out var ti) || ti >= tableBlocks.Count || key != ContractInvoiceTables.SlotPrefix + ti) continue;
            tableBlocks[ti].TableSlotId = key;
            slots.Add(ContractInvoiceTables.NewSlot(ti, ContractInvoiceTables.Headers(tableBlocks[ti].Rows)));
        }
        var unknown = mapBySlot.Keys.FirstOrDefault(k => slots.All(s => s.SlotId != k));
        if (unknown != null) return Result<ContractSavedDto>.Invalid("نگاشت ارسال‌شده با فایل جور نیست؛ صفحه را دوباره باز کنید");

        var fields = new List<ContractTemplateField>();
        var replacements = new Dictionary<string, string>();
        var usedTags = new HashSet<string>();
        foreach (var slot in slots)
        {
            mapBySlot.TryGetValue(slot.SlotId, out var m);
            if (slot.Kind == ContractInvoiceTables.Kind)
            {
                var table = TableField(slot, m);
                if (table is null) return Result<ContractSavedDto>.Invalid("ستون انتخاب‌شده برای جدول معتبر نیست");
                fields.Add(table);
                continue;
            }
            var mode = m?.Mode;
            if (mode is not ("field" or "manual" or "skip")) mode = "skip";
            var f = new ContractTemplateField { SlotId = slot.SlotId, Mode = mode };
            var fmt = ContractFormatter.ApiFormatOfToken(m?.Format) ?? (slot.Kind == "tag" ? ContractFormatter.ApiFormatOfToken(slot.TagArg) : null);
            if (mode == "field")
            {
                if (!ContractFieldCatalog.IsValidKey(m.FieldKey)) return Result<ContractSavedDto>.Invalid("یکی از فیلدهای انتخاب‌شده معتبر نیست");
                f.FieldKey = m.FieldKey; f.Format = fmt;
                replacements[slot.SlotId] = TagOf(m.FieldKey, fmt);
            }
            else if (mode == "manual")
            {
                var label = (m.ManualLabel ?? "").Trim();
                if (label.Length == 0) label = slot.Kind == "tag" ? slot.TagName.Replace('_', ' ') : (string.IsNullOrWhiteSpace(slot.Label) ? "مقدار" : slot.Label);
                if (label.Length > 120) label = label[..120];
                var tag = SanitizeTag(label, usedTags);
                f.ManualLabel = label; f.ManualTag = tag;
                f.ManualDefault = m.ManualDefault?.Length > 500 ? m.ManualDefault[..500] : m.ManualDefault;
                f.Multiline = m.Multiline;
                replacements[slot.SlotId] = "{{" + tag + "}}";
            }
            else if (slot.Kind == "tag") replacements[slot.SlotId] = ""; // an unmapped tag must not reach the printed contract
            fields.Add(f);
        }
        var tagged = engine.BuildTagged(original, replacements);
        var placement = fields.Any(f => f.Mode == ContractInvoiceTables.Mode) ? ContractInvoiceTables.PlacementTable
            : r.InvoicePlacement == ContractInvoiceTables.PlacementNone ? ContractInvoiceTables.PlacementNone
            : ContractInvoiceTables.PlacementEnd;

        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            if (template is null)
            {
                template = new ContractTemplate { Title = title, IsActive = r.IsActive };
                uow.ContractTemplates.Add(template);
                var first = await uow.SaveChangesAsync(tct);
                if (!first.Success) return first.Failed<ContractSavedDto>();
            }
            else
            {
                template.Title = title; template.IsActive = r.IsActive;
                template.ModifiedTime = DateTime.UtcNow;
                var keep = typeIds.ToHashSet();
                foreach (var pt in template.ProjectTypes.Where(p => !keep.Contains(p.ProjectTypeId)).ToList()) uow.ContractTemplateProjectTypes.Remove(pt);
            }
            var existing = template.ProjectTypes.Select(p => p.ProjectTypeId).ToHashSet();
            foreach (var id in typeIds.Where(i => !existing.Contains(i)))
                uow.ContractTemplateProjectTypes.Add(new ContractTemplateProjectType { TemplateId = template.Id, ProjectTypeId = id });

            var next = (await uow.ContractTemplateVersions.Where(v => v.TemplateId == template.Id).MaxAsync(v => (int?)v.VersionNo, tct) ?? 0) + 1;
            var version = new ContractTemplateVersion
            {
                TemplateId = template.Id, VersionNo = next, FileName = fileName, OriginalFile = original, TaggedFile = tagged,
                AnalysisJson = JsonSerializer.Serialize(analysis.Data, ContractJson.Options), InvoicePlacement = placement
            };
            foreach (var f in fields) version.Fields.Add(f);
            uow.ContractTemplateVersions.Add(version);
            var second = await uow.SaveChangesAsync(tct);
            if (!second.Success) return second.Failed<ContractSavedDto>();

            template.CurrentVersionId = version.Id;
            var third = await uow.SaveChangesAsync(tct);
            if (!third.Success) return third.Failed<ContractSavedDto>();
            return Result<ContractSavedDto>.Ok(new ContractSavedDto { Id = template.Id, VersionNo = version.VersionNo });
        }, ct);
    }

    /// <summary>نگاشت جدول خدمات؛ عنوان ستون‌ها از خود فایل خوانده می‌شود. null = ستون نامعتبر.</summary>
    private static ContractTemplateField TableField(ContractSlot slot, ContractMappingDto m)
    {
        var chosen = (m?.Columns ?? []).GroupBy(c => c.Index).ToDictionary(g => g.Key, g => g.Last().Column);
        var columns = slot.Columns.Select(c => new ContractColumnMapping
        {
            Index = c.Index, Header = c.Header,
            Column = chosen.TryGetValue(c.Index, out var column) && !string.IsNullOrEmpty(column) ? column : null
        }).ToList();
        if (columns.Any(c => c.Column != null && !ContractInvoiceTables.Columns.Contains(c.Column))) return null;
        return new ContractTemplateField
        {
            SlotId = slot.SlotId, Mode = m?.Mode == ContractInvoiceTables.Mode ? ContractInvoiceTables.Mode : "skip",
            ColumnsJson = JsonSerializer.Serialize(columns, ContractJson.Options), ShowTotals = m?.ShowTotals ?? true
        };
    }

    private static string TagOf(string key, string fmt)
    {
        string name, arg = ContractFormatter.TokenOfApiFormat(fmt);
        if (key.StartsWith(ContractFieldCatalog.ItemCountPrefix)) { name = "تعداد"; arg = key[ContractFieldCatalog.ItemCountPrefix.Length..]; }
        else if (key.StartsWith(ContractFieldCatalog.ItemPricePrefix)) { name = "نرخ"; arg = key[ContractFieldCatalog.ItemPricePrefix.Length..]; }
        else name = ContractFieldCatalog.DynamicTagName(key) ?? ContractFieldCatalog.Find(key).Tag;
        return "{{" + name + (string.IsNullOrEmpty(arg) ? "" : ":" + arg) + "}}";
    }

    private static string SanitizeTag(string label, HashSet<string> used)
    {
        var chars = label.Trim().Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '‌' ? c : '_').ToArray();
        var baseTag = string.Join("_", new string(chars).Split('_', StringSplitOptions.RemoveEmptyEntries));
        if (baseTag.Length == 0) baseTag = "مقدار";
        if (baseTag.Length > 70) baseTag = baseTag[..70];
        var tag = baseTag; var i = 2;
        // Norm() is what printing compares, so uniqueness must hold under it. Reserved catalog names are avoided too.
        while (!used.Add(ContractFieldCatalog.Norm(tag)) || ContractFieldCatalog.FindByTag(tag) != null
               || ContractFieldCatalog.ItemColumns.ContainsKey(ContractFieldCatalog.Norm(tag)))
            tag = baseTag + "_" + i++;
        return tag;
    }
}

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public record SetContractTemplateActiveCommand(long Id, bool IsActive) : IRequest<Result>;

public class SetContractTemplateActiveHandler(IStudioUnitOfWork uow) : IRequestHandler<SetContractTemplateActiveCommand, Result>
{
    public async Task<Result> Handle(SetContractTemplateActiveCommand r, CancellationToken ct)
    {
        var t = await uow.ContractTemplates.SingleOrDefaultAsync(x => x.Id == r.Id, ct);
        if (t is null) return Result.NotFound("قالب یافت نشد");
        t.IsActive = r.IsActive;
        t.ModifiedTime = DateTime.UtcNow;
        return await uow.SaveChangesAsync(ct);
    }
}

public record DownloadContractTemplateQuery(long Id, string Kind) : IRequest<Result<ContractFileDto>>;

public class DownloadContractTemplateHandler(IStudioUnitOfWork uow) : IRequestHandler<DownloadContractTemplateQuery, Result<ContractFileDto>>
{
    public async Task<Result<ContractFileDto>> Handle(DownloadContractTemplateQuery r, CancellationToken ct)
    {
        var tagged = !string.Equals(r.Kind, "original", StringComparison.OrdinalIgnoreCase);
        var v = await uow.ContractTemplates.AsNoTracking().Where(x => x.Id == r.Id)
            .Select(x => new { x.CurrentVersion.FileName, Data = tagged ? x.CurrentVersion.TaggedFile : x.CurrentVersion.OriginalFile }).SingleOrDefaultAsync(ct);
        if (v?.Data is null) return Result<ContractFileDto>.NotFound("قالب یافت نشد");
        var name = Path.GetFileNameWithoutExtension(v.FileName) + (tagged ? "-tagged" : "") + ".docx";
        return Result<ContractFileDto>.Ok(new ContractFileDto { Content = v.Data, ContentType = ContractTypes.Docx, FileName = name });
    }
}

#endregion
