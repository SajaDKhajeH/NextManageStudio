using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.ProjectWorker.StepSms;

/// <summary>
/// The customer SMS of a preparation step (photo, film, album): sent a little after the project enters the step.
/// Settings of a step live on its own <see cref="NotificationTemplate"/> (<c>Item.NotificationTemplateId</c>).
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

    public static string TemplateKey(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => DesignerStepChange.DesignerStepChangeKey,
        ProjectWorkKind.Video => EditorStepChange.EditorStepChangeKey,
        _ => AlbumStepChange.AlbumStepChangeKey
    };

    public static short CategoryId(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => (short)Categories.DesignerSteps,
        ProjectWorkKind.Video => (short)Categories.EditorSteps,
        _ => (short)Categories.AlbumSteps
    };

    /// <summary>The board of a step; null for an item that is not a preparation step.</summary>
    public static ProjectWorkKind? WorkOf(short categoryId) => (Categories)categoryId switch
    {
        Categories.DesignerSteps => ProjectWorkKind.Photo,
        Categories.EditorSteps => ProjectWorkKind.Video,
        Categories.AlbumSteps => ProjectWorkKind.Album,
        _ => null
    };

    /// <summary>
    /// The first active step of a board, whoever asks. It never sends: a project lands there when its designer or editor is
    /// chosen, which says nothing about when the work starts. Tenant filters are bypassed for the SMS worker.
    /// </summary>
    public static Task<long> FirstStepIdAsync(IStudioUnitOfWork uow, int tenantId, short categoryId, CancellationToken ct)
        => uow.Items.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.Deleted && x.Active && x.CategoryId == categoryId)
            .OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);

    public static string Text(string template, string familyTitle, string stepTitle)
        => (template ?? "").Replace(StepTitleKey, stepTitle).Replace(FamilyTitleKey, familyTitle);
}
