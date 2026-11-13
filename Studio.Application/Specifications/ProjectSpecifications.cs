using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Specifications;

public static class ProjectSpecifications
{
    public static IQueryable<Project> WhereRulesNotAgreed(
        this IQueryable<Project> query,
        IStudioUnitOfWork uow)
    {
        return query.Where(p =>
            !uow.ProjectAcceptedRules.Any(a => a.ProjectId == p.Id));
    }

    /// <summary>
    /// Projects whose rules SMS was sent (APP-102): a rules-acceptance link exists for the project and a successful SMS
    /// of the project was created at or after it. (Was: ANY successful SMS of the project, e.g. a debt reminder.)
    /// Links created before APP-102 carry the project only in their JSON data and are matched on it.
    /// </summary>
    public static IQueryable<Project> WhereRulesSmsSent(
        this IQueryable<Project> query,
        IStudioUnitOfWork uow)
    {
        // Same condition as RulesSmsNotifications, written inline: EF cannot translate a method call inside the lambda.
        return query.Where(p => uow.Notifications.Any(n =>
            n.ProjectId == p.Id &&
            n.SentTime != null &&
            n.FailedTime == null &&
            uow.ShortUrls.Any(s =>
                s.ShortUrlType == ShortUrlTypes.RulesAcceptance &&
                (s.TypeEntityId == p.Id ||
                 (s.TypeEntityId == null && EF.Functions.Like(s.JsonData, "%\"ProjectId\":" + p.Id.ToString() + ",%"))) &&
                n.CreationTime >= s.CreationTime)));
    }

    /// <summary>Successful SMS of <paramref name="projectId"/> sent together with (at/after) one of its rules links.</summary>
    public static IQueryable<Domain.Entities.Notification> RulesSmsNotifications(IStudioUnitOfWork uow, long projectId)
        => uow.Notifications.Where(n =>
            n.ProjectId == projectId &&
            n.SentTime != null &&
            n.FailedTime == null &&
            uow.ShortUrls.Any(s =>
                s.ShortUrlType == ShortUrlTypes.RulesAcceptance &&
                (s.TypeEntityId == projectId ||
                 (s.TypeEntityId == null && EF.Functions.Like(s.JsonData, "%\"ProjectId\":" + projectId.ToString() + ",%"))) &&
                n.CreationTime >= s.CreationTime));
}