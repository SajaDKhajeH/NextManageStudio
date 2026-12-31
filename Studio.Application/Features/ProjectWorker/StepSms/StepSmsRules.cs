using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.ProjectWorker.StepSms;

/// <summary>
/// What is shared about the customer SMS of a preparation step (photo, film, album). Since the flows, such an SMS is an
/// action of a flow (<c>Features/Flows</c>); the step's own <see cref="NotificationTemplate"/> only keeps the old text.
/// </summary>
public static class StepSmsRules
{
    /// <summary>A card that was moved by mistake can be taken back before the customer hears of it.</summary>
    public const int DelayMinutes = 10;

    public const string FamilyTitleKey = DesignerStepChange.Keys.FamilyTitle;
    public const string StepTitleKey = DesignerStepChange.Keys.StepTitle;

    public static readonly string[] TemplateKeys =
        [DesignerStepChange.DesignerStepChangeKey, EditorStepChange.EditorStepChangeKey, AlbumStepChange.AlbumStepChangeKey];

    public static readonly short[] StepCategories =
        [(short)Categories.DesignerSteps, (short)Categories.EditorSteps, (short)Categories.AlbumSteps];

    /// <summary>The board of a step; null for an item that is not a preparation step.</summary>
    public static ProjectWorkKind? WorkOf(short categoryId) => (Categories)categoryId switch
    {
        Categories.DesignerSteps => ProjectWorkKind.Photo,
        Categories.EditorSteps => ProjectWorkKind.Video,
        Categories.AlbumSteps => ProjectWorkKind.Album,
        _ => null
    };
}
