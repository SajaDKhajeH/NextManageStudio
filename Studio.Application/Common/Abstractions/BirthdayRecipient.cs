namespace Studio.Application.Common.Abstractions;

public sealed class BirthdayRecipient
{
    public string PhoneNumber { get; init; } = default!;
    public string FamilyTitle { get; init; } = default!;
    public string MotherName { get; init; } = string.Empty;
    public string FatherName { get; init; } = string.Empty;
}
