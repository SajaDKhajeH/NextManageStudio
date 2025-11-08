using System.Text.Json;
using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.ProjectRulesAcceptance.Commands.ProjectRulesAcceptanceCreate;

public class ProjectRulesAcceptanceCreateCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<ProjectRulesAcceptanceCreateCommand, Result>
{
    public async Task<Result> Handle(ProjectRulesAcceptanceCreateCommand request, CancellationToken ct)
    {
        var shortUrl = await uow.ShortUrls
            .Where(x => x.Token == request.Token)
            .SingleOrDefaultAsync(ct);

        var tenantId = currentTenantService.CurrentTenant.TenantId;

        if (shortUrl == null)
        {
            return Result.Failed("لینک نامعتبر است!");
        }

        if (!shortUrl.IsActive)
        {
            return Result.Failed("لینک غیرفعال شده است!");
        }

        if (shortUrl.ExpiresAt != null)
        {
            if (DateTime.UtcNow > shortUrl.ExpiresAt)
            {
                return Result.Failed("لینک منقضی شده است!");
            }
        }


        if (shortUrl.TenantId != tenantId)
        {
            return Result.Failed("درخوست عیجیبیست!!!");
        }

        shortUrl.LastClickJsonInfo = JsonSerializer.Serialize(request.ClickInfo);
        shortUrl.UsedAt = DateTime.UtcNow;

        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
        {
            return Result.Failed(result.Message);
        }

        var json = JsonSerializer.Deserialize<ShortUrlProjectRuleInfo>(shortUrl.JsonData);

        var project = await uow.Projects
            .Where(x => x.Id == json.ProjectId)
            .Select(x => new { x.ProjectTypeId })
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        var rulesText = await uow.Items
            .Where(x => x.Id == project.ProjectTypeId)
            .Select(x => x.Desc)
            .FirstOrDefaultAsync(ct);

        var rule = new ProjectAcceptedRule(
            json.CustomerId,
            json.ProjectId,
            project.ProjectTypeId,
            rulesText
        );

        uow.ProjectAcceptedRules.Add(rule);
        var res = await uow.SaveChangesAsync(ct);

        return res;
    }
}