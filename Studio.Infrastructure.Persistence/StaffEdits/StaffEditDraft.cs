using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.StaffEdits;

/// <summary>How a stored value is turned into words.</summary>
internal enum ValueKind
{
    Text, Date, Clock, Number, Minutes, Amount, YesNo,
    Item, User, UserRole, Family, Product, Project
}

/// <summary>One value of one field: what is stored, or an id whose title is looked up later.</summary>
internal sealed record DraftField(string Label, ValueKind Kind, object From, object To)
{
    /// <summary>An amount beside the text (the sum of an invoice line).</summary>
    public decimal? FromAmount { get; init; }
    public decimal? ToAmount { get; init; }
    /// <summary>An id whose title completes the label: the product of a line, the person of a wage.</summary>
    public ValueKind LabelKind { get; init; }
    public long LabelId { get; init; }
}

internal sealed class StaffEditDraft(StaffEditSubject subject, StaffEditKind kind, long subjectId)
{
    public StaffEditSubject Subject { get; } = subject;
    public StaffEditKind Kind { get; } = kind;
    public long SubjectId { get; } = subjectId;
    public string Title { get; set; }
    /// <summary>The title is that of this item (the type of an expense or a follow-up).</summary>
    public long? TitleItemId { get; set; }
    public long? FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public List<DraftField> Fields { get; } = [];
}
