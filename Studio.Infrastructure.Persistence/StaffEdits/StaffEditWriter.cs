using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.StaffWork;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.StaffEdits;

/// <summary>Turns the drafts into rows: ids become the titles of this moment, looked up in one query per kind.</summary>
internal sealed class StaffEditWriter(StudioDbContext db)
{
    private readonly Dictionary<ValueKind, Dictionary<long, string>> _titles = [];

    public async Task<List<StaffEdit>> WriteAsync(List<StaffEditDraft> drafts, CancellationToken ct)
    {
        await LoadTitlesAsync(drafts, ct);
        // A project that only changed through one of its times has not been named yet.
        return drafts.Select(draft => new StaffEdit
        {
            Subject = draft.Subject,
            Kind = draft.Kind,
            SubjectId = draft.SubjectId,
            FamilyId = draft.FamilyId is > 0 ? draft.FamilyId : draft.Subject == StaffEditSubject.Project ? _projectFamilies.GetValueOrDefault(draft.SubjectId) : null,
            ProjectId = draft.ProjectId is > 0 ? draft.ProjectId : null,
            Title = Cut(draft.Title ?? (draft.TitleItemId is { } item ? Title(ValueKind.Item, item) : draft.Subject switch
            {
                StaffEditSubject.Project => Title(ValueKind.Project, draft.SubjectId),
                StaffEditSubject.Customer => Title(ValueKind.Family, draft.SubjectId),
                _ => null
            }), StaffEdit.TitleMaxLength),
            Fields = draft.Fields.Select(Field).ToList()
        }).ToList();
    }

    private StaffEditField Field(DraftField x)
    {
        var amount = x.Kind == ValueKind.Amount;
        return new StaffEditField
        {
            Label = Cut(x.LabelId > 0 ? $"{x.Label} {Title(x.LabelKind, x.LabelId)}" : x.Label, StaffEditField.LabelMaxLength),
            FromText = amount ? null : Cut(Words(x.Kind, x.From), StaffEditField.TextMaxLength),
            ToText = amount ? null : Cut(Words(x.Kind, x.To), StaffEditField.TextMaxLength),
            FromAmount = amount ? x.From as decimal? : x.FromAmount,
            ToAmount = amount ? x.To as decimal? : x.ToAmount
        };
    }

    private string Words(ValueKind kind, object value) => kind switch
    {
        ValueKind.YesNo => value is null ? null : value is true ? "بله" : "خیر",
        _ when StaffEditCollector.IsEmpty(value) => null,
        ValueKind.Date => StaffEditCollector.DateText(value),
        ValueKind.Clock => StaffEditCollector.ClockText(value),
        ValueKind.Minutes => $"{value} دقیقه",
        ValueKind.Number => Convert.ToString(value, CultureInfo.InvariantCulture),
        ValueKind.Text => StaffEditCollector.Text(value),
        _ => value is long id ? Title(kind, id) : null
    };

    private string Title(ValueKind kind, long id) => _titles.GetValueOrDefault(kind)?.GetValueOrDefault(id) ?? $"شماره {id}";

    private Dictionary<long, long?> _projectFamilies = [];

    private async Task LoadTitlesAsync(List<StaffEditDraft> drafts, CancellationToken ct)
    {
        var wanted = drafts.SelectMany(x => x.Fields).SelectMany(x => new[] { (x.Kind, Id: x.From as long?), (x.Kind, x.To as long?), (x.LabelKind, x.LabelId) })
            .Concat(drafts.Select(x => (ValueKind.Item, x.TitleItemId)))
            .Concat(drafts.Where(x => x.Subject == StaffEditSubject.Project).Select(x => (ValueKind.Project, (long?)x.SubjectId)))
            .Concat(drafts.Where(x => x.Subject == StaffEditSubject.Customer).Select(x => (ValueKind.Family, (long?)x.SubjectId)))
            .Where(x => x.Item2 is > 0 && x.Item1 >= ValueKind.Item)
            .ToLookup(x => x.Item1, x => x.Item2.Value);

        // Deleted ones too: the old value may be gone by now. Without the filters the tenant must be named here.
        var tenantId = db.CurrentTenantId;
        foreach (var group in wanted)
        {
            var ids = group.Distinct().ToList();
            _titles[group.Key] = group.Key switch
            {
                ValueKind.Item => await db.Set<Item>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                    .Select(x => new { x.Id, x.Title }).ToDictionaryAsync(x => x.Id, x => x.Title, ct),
                ValueKind.User => await db.Set<User>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                    .Select(x => new { x.Id, Title = x.FirstName + " " + x.LastName }).ToDictionaryAsync(x => x.Id, x => x.Title.Trim(), ct),
                ValueKind.UserRole => await db.Set<UserRole>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                    .Select(x => new { x.Id, Title = x.User.FirstName + " " + x.User.LastName + " (" + x.Role.Title + ")" }).ToDictionaryAsync(x => x.Id, x => x.Title.Trim(), ct),
                ValueKind.Family => await db.Set<Family>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                    .Select(x => new { x.Id, x.Title }).ToDictionaryAsync(x => x.Id, x => x.Title, ct),
                ValueKind.Product => await db.Set<Product>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                    .Select(x => new { x.Id, x.Title }).ToDictionaryAsync(x => x.Id, x => x.Title, ct),
                _ => await ProjectsAsync(tenantId, ids, ct)
            };
        }
    }

    private async Task<Dictionary<long, string>> ProjectsAsync(int tenantId, List<long> ids, CancellationToken ct)
    {
        var projects = await db.Set<Project>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
            .Select(x => new { x.Id, x.Code, x.Title, x.FamilyId }).ToListAsync(ct);
        _projectFamilies = projects.ToDictionary(x => x.Id, x => (long?)x.FamilyId);
        return projects.ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.Code) ? x.Title : x.Code);
    }

    private static string Cut(string text, int length) => text is null || text.Length <= length ? text : text[..(length - 1)] + "…";
}
