using Microsoft.Extensions.Localization;
using Studio.Application;
using Studio.Application.Features.Families.Commands.Shared;
using Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

namespace Studio.UnitTests.Families;

/// <summary>APP-206: parents are optional; their rules run only when sent.</summary>
public class FamilyUpsertValidatorTests
{
    private static UpdateFamilyWithDetailsCommandValidator Validator() => new(new KeyLocalizer());

    [Fact]
    public void Missing_parents_do_not_throw()
    {
        var result = Validator().Validate(new UpdateFamilyWithDetailsCommand { Id = 1, Title = "خانواده" });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void A_sent_parent_is_still_validated()
    {
        var result = Validator().Validate(new UpdateFamilyWithDetailsCommand
        {
            Id = 1,
            Title = "خانواده",
            Father = new PersonDto { FirstName = "a", Mobile = "0913abc" }
        });
        Assert.False(result.IsValid);
    }

    private sealed class KeyLocalizer : IStringLocalizer<SharedResource>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
