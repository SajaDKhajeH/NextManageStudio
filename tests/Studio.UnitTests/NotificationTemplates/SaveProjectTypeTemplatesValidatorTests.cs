using Studio.Application.Features.NotificationTemplates;
using Studio.Application.Features.NotificationTemplates.Commands.SaveProjectTypeTemplates;

namespace Studio.UnitTests.NotificationTemplates;

public class SaveProjectTypeTemplatesValidatorTests
{
    private readonly SaveProjectTypeTemplatesCommandValidator _sut = new();

    private static SaveProjectTypeTemplatesCommand Command(params ProjectTypeTemplateInput[] templates)
        => new() { ProjectTypeId = 12, Templates = [.. templates] };

    private static ProjectTypeTemplateInput Valid(string key = "ScheduleReminder") => new()
    {
        Key = key,
        Active = true,
        SendToMother = true,
        SendToFather = false,
        Text = "{{عنوان خانواده}} عزیز"
    };

    [Fact]
    public void All_seven_customizable_keys_are_accepted()
    {
        var command = Command(PerProjectTypeTemplateKeys.All.Select(k => Valid(k)).ToArray());
        Assert.True(_sut.Validate(command).IsValid);
        Assert.Equal(7, PerProjectTypeTemplateKeys.All.Length);
    }

    [Fact]
    public void Unknown_key_is_rejected()
        => Assert.False(_sut.Validate(Command(Valid("Welcome"))).IsValid);

    [Fact]
    public void Duplicate_keys_are_rejected()
        => Assert.False(_sut.Validate(Command(Valid(), Valid())).IsValid);

    [Fact]
    public void Active_message_needs_text_and_a_recipient()
    {
        var noText = Valid(); noText.Text = " ";
        var noRecipient = Valid(); noRecipient.SendToMother = false; noRecipient.SendToFather = false;

        Assert.False(_sut.Validate(Command(noText)).IsValid);
        Assert.False(_sut.Validate(Command(noRecipient)).IsValid);
    }

    [Fact]
    public void Inactive_message_may_be_empty()
    {
        var off = Valid(); off.Active = false; off.Text = ""; off.SendToMother = false;
        Assert.True(_sut.Validate(Command(off)).IsValid);
    }

    [Fact]
    public void Missing_project_type_or_templates_is_rejected()
    {
        Assert.False(_sut.Validate(new SaveProjectTypeTemplatesCommand { ProjectTypeId = 0, Templates = [Valid()] }).IsValid);
        Assert.False(_sut.Validate(new SaveProjectTypeTemplatesCommand { ProjectTypeId = 12 }).IsValid);
    }
}
