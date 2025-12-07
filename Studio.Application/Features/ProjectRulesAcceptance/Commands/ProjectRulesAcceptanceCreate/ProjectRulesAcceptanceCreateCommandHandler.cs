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

        var json = JsonSerializer.Deserialize<ShortUrlProjectRuleInfo>(shortUrl.JsonData);

        if (json.CustomerId == 0)
        {
            var payJson = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);
            json = new ShortUrlProjectRuleInfo
            {
                CustomerId = payJson.PersonId,
                ProjectId = payJson.ProjectId ?? 0
            };
        }

        var project = await uow.Projects
            .Where(x => x.Id == json.ProjectId)
            .Select(x => new { x.ProjectTypeId })
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        var accepted = await uow.ProjectAcceptedRules
            .Where(x => x.ProjectId == json.ProjectId && x.CustomerId == json.CustomerId)
            .AnyAsync(ct);
        if (accepted)
        {
            return Result.Failed("قوانین را قبلاً تأیید کردید!");
        }

        var rulesText = await uow.Items
            .Where(x => x.Id == project.ProjectTypeId)
            .Select(x => x.Desc)
            .FirstOrDefaultAsync(ct);

        var rule = new ProjectAcceptedRule(
            json.CustomerId,
            json.ProjectId,
            project.ProjectTypeId,
            rulesText,
            createdById: json.CustomerId
        );

        uow.ProjectAcceptedRules.Add(rule);
        var res = await uow.SaveChangesAsync(ct);

        return res;
    }
}