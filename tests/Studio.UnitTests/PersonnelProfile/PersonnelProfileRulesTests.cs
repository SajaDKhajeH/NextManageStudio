using Studio.Application.Features.PersonnelProfile;
using Studio.Domain.Enums;

namespace Studio.UnitTests.PersonnelProfile;

public class PersonnelProfileRulesTests
{
    [Theory]
    [InlineData(Roles.Photographer, true, true, true)]     // own profile
    [InlineData(Roles.Photographer, false, false, false)]  // another person's
    [InlineData(Roles.Designer, false, false, false)]
    [InlineData(Roles.Admin, false, true, true)]
    [InlineData(Roles.Secretary, false, false, true)]
    [InlineData(Roles.Secretary, false, true, false)]      // never an Admin's
    public void Who_may_open_whose_profile(Roles viewer, bool self, bool targetIsAdmin, bool expected)
        => Assert.Equal(expected, PersonnelProfileRules.CanViewPerson(viewer, self, targetIsAdmin));

    [Fact]
    public void Sections_without_a_source_are_never_granted()
    {
        var admin = PersonnelProfileRules.AllowedSections(Roles.Admin, alerts: true);
        foreach (var section in new[] { "completed", "performance", "finance", "feedback", "attendance" })
            Assert.False(admin[section], section);
        Assert.True(admin["followups"]);
        Assert.True(admin["alerts"]);

        var photographer = PersonnelProfileRules.AllowedSections(Roles.Photographer, alerts: false);
        Assert.True(photographer["tasks"]);
        Assert.False(photographer["followups"]);
        Assert.False(photographer["alerts"]);
    }

    [Theory]
    [InlineData(false, false, "1405/09/01", "چاپ", "overdue")]
    [InlineData(false, false, "1405/09/20", "چاپ", "inProgress")]
    [InlineData(false, false, null, null, "pending")]
    [InlineData(false, true, "1405/09/01", "چاپ", "completed")]
    [InlineData(true, false, "1405/09/01", "چاپ", "cancelled")]
    public void Production_status(bool cancelled, bool finished, string? due, string? stage, string expected)
        => Assert.Equal(expected, PersonnelProfileRules.ProductionStatus(cancelled, finished, due!, stage!, "1405/09/10"));

    [Theory]
    [InlineData("tasks", "completed", null, null, 1, 20)]       // not offered for tasks
    [InlineData("shifts", "open", null, null, 1, 20)]           // the section has no status filter
    [InlineData("tasks", null, "1405/13/01", null, 1, 20)]
    [InlineData("tasks", null, "1405/09/10", "1405/09/01", 1, 20)]
    [InlineData("tasks", null, null, null, 0, 20)]
    [InlineData("tasks", null, null, null, 1, 21)]
    public void Invalid_filters_are_rejected(string section, string? status, string? from, string? to, int page, int size)
        => Assert.NotNull(PersonnelProfileRules.Validate(section, null!, status!, null!, from!, to!, page, size).Error);

    [Fact]
    public void Role_date_and_search_filters_combine_and_drop_unattributed_rows()
    {
        List<PersonnelRow> rows =
        [
            new() { Id = "a", Title = "عکس نوزاد", RoleIds = ["legacy_1", "legacy_2"], DateKey = "1405/09/05" },
            new() { Id = "b", Title = "پیگیری", DateKey = "1405/09/05" },
            new() { Id = "c", Title = "عکس عروسی", RoleIds = ["legacy_2"], DateKey = "1405/10/01" },
            new() { Id = "d", Title = "بدون موعد", RoleIds = ["legacy_2"] }
        ];
        List<string> Run(string? roleId, string? q, string? from, string? to)
        {
            var (filter, error) = PersonnelProfileRules.Validate("tasks", roleId!, null!, q!, from!, to!, 1, 20);
            Assert.Null(error);
            return PersonnelProfileRules.Filter(rows, filter).Select(r => r.Id).ToList();
        }

        Assert.Equal(["a", "c", "d"], Run("legacy_2", null, null, null));
        Assert.Equal(["a"], Run("legacy_2", null, "۱۴۰۵/۹/۱", "1405/09/30"));
        Assert.Equal(["a", "c"], Run(null, "عكس", null, null)); // Arabic kaf
        Assert.Equal(["b"], PersonnelProfileRules.Page(rows, 2, 1).Select(r => r.Id));
    }
}
