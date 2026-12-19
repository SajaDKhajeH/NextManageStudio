using Studio.Domain.Entities;

namespace Studio.Application.Features.Families.Commands.Shared;

public static class ChildNames
{
    /// <summary>The child's own last name when it was entered, otherwise the father's (what documents used before).</summary>
    public static string FullName(string firstName, string childLastName, string fatherLastName)
        => $"{firstName} {(string.IsNullOrWhiteSpace(childLastName) ? fatherLastName : childLastName.Trim())}".Trim();

    /// <summary>Trimmed, <c>null</c> when blank, cut to the column length (the field is optional and never blocks a save).</summary>
    public static string Clean(string lastName)
    {
        var trimmed = lastName?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        return trimmed.Length > Child.NameMaxLength ? trimmed[..Child.NameMaxLength] : trimmed;
    }
}
