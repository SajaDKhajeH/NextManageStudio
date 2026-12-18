using Microsoft.Extensions.Localization;
using Studio.Application;
using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;

namespace Studio.UnitTests.Projects;

/// <summary>A video without an editor must be rejected as a validation error, never reach the builder (500 NullReference).</summary>
public class ProjectVideoEditorValidationTests
{
    private sealed class Localizer : IStringLocalizer<SharedResource>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private static CreateProjectCommand Command(ItemComboBoxDto? editor) => new()
    {
        ProjectCode = "21462",
        FamilyId = 1,
        ProjectTimes =
        [
            new ProjectTimeModel
            {
                Date = "1405/09/24", Time = "04:30",
                Location = new ItemComboBoxDto { Id = 1 }, Hall = new ItemComboBoxDto { Id = 1 },
                VideosActive = true,
                Videos = [new ProjectVideoItemModel { Title = "x", Editor = editor! }]
            }
        ]
    };

    private static readonly CreateProjectCommandValidator Validator = new(new Localizer());

    [Fact]
    public void Video_without_editor_is_a_validation_error()
    {
        var result = Validator.Validate(Command(null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "تدوینگر باید مشخص شود");
    }

    [Fact]
    public void Video_with_zero_editor_id_is_a_validation_error()
    {
        var result = Validator.Validate(Command(new ItemComboBoxDto { Id = 0 }));

        Assert.Contains(result.Errors, e => e.ErrorMessage == "تدوینگر معتبر نیست");
    }

    [Fact]
    public void Video_with_editor_passes_the_editor_rule()
    {
        var result = Validator.Validate(Command(new ItemComboBoxDto { Id = 688 }));

        Assert.DoesNotContain(result.Errors, e => e.ErrorMessage.StartsWith("تدوینگر"));
    }
}
