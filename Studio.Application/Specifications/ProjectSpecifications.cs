using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using System.Linq.Expressions;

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
        => query.Where(RulesSmsSent(uow));

    /// <summary>APP-103: the complement of <see cref="WhereRulesSmsSent"/> (the list filter used the "sent" predicate).</summary>
    public static IQueryable<Project> WhereRulesSmsNotSent(
        this IQueryable<Project> query,
        IStudioUnitOfWork uow)
    {
        var sent = RulesSmsSent(uow);
        return query.Where(Expression.Lambda<Func<Project, bool>>(Expression.Not(sent.Body), sent.Parameters));
    }

    /// <summary>
    /// The project-level "rules SMS sent" condition, built once so "sent" and "not sent" cannot drift apart. Written as
    /// an expression (same rule as <see cref="RulesSmsNotifications"/>) because EF cannot translate a method call inside
    /// the filter lambda.
    /// </summary>
    private static Expression<Func<Project, bool>> RulesSmsSent(IStudioUnitOfWork uow)
        => p => uow.Notifications.Any(n =>
            n.ProjectId == p.Id &&
            n.SentTime != null &&
            n.FailedTime == null &&
            uow.ShortUrls.Any(s =>
                s.ShortUrlType == ShortUrlTypes.RulesAcceptance &&
                (s.TypeEntityId == p.Id ||
                 (s.TypeEntityId == null && EF.Functions.Like(s.JsonData, "%\"ProjectId\":" + p.Id.ToString() + ",%"))) &&
                n.CreationTime >= s.CreationTime));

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