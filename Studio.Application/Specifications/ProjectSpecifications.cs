using Studio.Domain.Entities.Projects;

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

    public static IQueryable<Project> WhereRulesSmsSent(
        this IQueryable<Project> query,
        IStudioUnitOfWork uow)
    {
        return query.Where(p =>
            uow.Notifications.Any(n =>
                n.ProjectId == p.Id &&
                n.SentTime != null &&
                n.FailedTime == null));
    }
}