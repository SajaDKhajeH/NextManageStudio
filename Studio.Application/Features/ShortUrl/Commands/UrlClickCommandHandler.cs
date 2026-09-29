using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;
using System.Text.Json;

namespace Studio.Application.Features.ShortUrl.Commands;

public class UrlClickCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow
) : IRequestHandler<UrlClickCommand, Result<UrlClickDto>>
{
    public async Task<Result<UrlClickDto>> Handle(UrlClickCommand request, CancellationToken ct)
    {
        var shortUrl = await uow.ShortUrls
            .Where(x => x.Token == request.Token)
            .SingleOrDefaultAsync(ct);

        var tenantId = currentTenantService.CurrentTenant.TenantId;

        if (shortUrl == null)
        {
            return Result<UrlClickDto>.Failed("لینک نامعتبر است!");
        }

        if (!shortUrl.IsActive)
        {
            return Result<UrlClickDto>.Failed("لینک غیرفعال شده است!");
        }

        if (shortUrl.ExpiresAt != null)
        {
            if (DateTime.Now > shortUrl.ExpiresAt)
            {
                return Result<UrlClickDto>.Failed("لینک منقضی شده است!");
            }
        }


        if (shortUrl.TenantId != tenantId)
        {
            return Result<UrlClickDto>.Failed("درخوست عیجیبیست!!!");
        }

        if (shortUrl.ShortUrlType == ShortUrlTypes.Payment)
        {
            var paymentGatewayName = await uow.Settings
                .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.PaymentGatewayName)
                .Select(x => x.Value)
                .SingleOrDefaultAsync(ct);

            if (string.IsNullOrEmpty(paymentGatewayName))
            {
                return Result<UrlClickDto>.Failed("اطلاعات درگاه پرداخت یافت نشد!!!");
            }
        }


        shortUrl.LastClickJsonInfo = JsonSerializer.Serialize(request.ClickInfo);
        shortUrl.UsedAt = DateTime.Now;

        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
        {
            return Result<UrlClickDto>.Failed(result.Message);
        }

        Result<UrlClickDto> res;

        if (shortUrl.ShortUrlType == ShortUrlTypes.Payment || shortUrl.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
        {

            var paidRow = await uow.OnlinePayments
                .Where(x => x.ShortUrlId == shortUrl.Id && x.VerifiedSuccess)
                .Select(x => new { x.Guid })
                .FirstOrDefaultAsync(ct);

            if (paidRow != null)
            {
                var uri = new Uri(shortUrl.Url);
                var domain = uri.Host;

                var protocol = currentTenantService.CurrentTenant.Protocol;
                var recieptUrl = $"{protocol}{domain}/PayResult?t={paidRow.Guid}";
                return Result<UrlClickDto>.Ok(new UrlClickDto
                {
                    RedirectUrl = recieptUrl
                });
            }

            res = await PaymentDetailsAsync(shortUrl, ct);
            if (!res.Success)
            {
                return res;
            }
            var json = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);
            res.Data.Type = ShortUrlTypes.Payment.ToString();
            if (res.Data?.Data?.AcceptRulesBeforePay ?? false)
            {
                var ruleRes = await RulesAcceptanceAsync(new ShortUrlProjectRuleInfo
                {
                    CustomerId = json.PersonId,
                    ProjectId = json.ProjectId,
                    ScheduleId = json.ScheduleId
                }, ct);
                if (ruleRes.Success)
                {
                    if (ruleRes.Data.Data.Accepted ?? false)
                    {
                        return res;
                    }
                    else
                    {
                        ruleRes.Data.Type = ShortUrlTypes.RulesAcceptance.ToString();
                        return ruleRes;
                    }

                }
            }
        }
        else if (shortUrl.ShortUrlType == ShortUrlTypes.RulesAcceptance)
        {
            res = await RulesAcceptanceAsync(shortUrl, ct);
            if (res.Success)
                res.Data.Type = shortUrl.ShortUrlType.ToString();
        }
        else
        {
            res = Result<UrlClickDto>.Failed("unknown short url type");
        }



        return res;
    }

    private async Task<Result<UrlClickDto>> RulesAcceptanceAsync(Domain.Entities.ShortUrl shortUrl,
        CancellationToken ct)
    {
        var json = JsonSerializer.Deserialize<ShortUrlProjectRuleInfo>(shortUrl.JsonData);
        return await RulesAcceptanceAsync(json, ct);
    }

    private async Task<Result<UrlClickDto>> RulesAcceptanceAsync(ShortUrlProjectRuleInfo json,
       CancellationToken ct)
    {
        long projectTypeId = 0;

        if ((json.ProjectId ?? 0) > 0)
        {
            //TODO:
            //var project = await uow.Projects
            //.Where(x => x.Id == json.ProjectId)
            //.Select(x => new { x.ProjectTypeId })
            //.SingleOrDefaultAsync(ct);

            //if (project == null)
            //{
            //    return Result<UrlClickDto>.Failed("پروژه ای با این شناسه یافت نشد!");
            //}
            projectTypeId = 0;// project.ProjectTypeId;
        }
        if ((json.ScheduleId ?? 0) > 0)
        {
            var schedule = await uow.Schedules
                .Where(x => x.Id == json.ScheduleId)
                .Select(x => new { x.PhotoTopicId })
                .SingleOrDefaultAsync(ct);

            if (schedule == null)
            {
                return Result<UrlClickDto>.Failed("نوبتی ای با این شناسه یافت نشد!");
            }
            projectTypeId = schedule.PhotoTopicId;
        }

        var rulesText = await uow.Items
        .Where(x => x.Id == projectTypeId)
        .Select(x => x.Desc)
        .FirstOrDefaultAsync(ct);

        var customer = await uow.Persons
            .Where(x => x.Id == json.CustomerId)
            .Select(x => new
            {
                FullName = $"{x.FirstName} {x.LastName}",
                x.Gender
            }).FirstOrDefaultAsync(ct);
        string customerName = customer?.FullName;
        if (string.IsNullOrWhiteSpace(customerName))
        {
            if (customer.Gender == Gender.Male)
            {
                customerName = await uow.Families
                    .Where(x => x.FatherId == json.CustomerId)
                    .Select(x => x.Title)
                    .FirstOrDefaultAsync(ct);
            }
            else if (customer.Gender == Gender.Female)
            {
                customerName = await uow.Families
                    .Where(x => x.MotherId == json.CustomerId)
                    .Select(x => x.Title)
                    .FirstOrDefaultAsync(ct);
            }
            else
            {
                customerName = "";
            }
        }

        ProjectAcceptedRule accepted = null;
        if ((json.ProjectId ?? 0) > 0)
        {
            accepted = await uow.ProjectAcceptedRules
            .Where(x => x.ProjectId == json.ProjectId && x.CustomerId == json.CustomerId)
            .FirstOrDefaultAsync(ct);
        }
        if ((json.ScheduleId ?? 0) > 0)
        {
            accepted = await uow.ProjectAcceptedRules
            .Where(x => x.ScheduleId == json.ScheduleId && x.CustomerId == json.CustomerId)
            .FirstOrDefaultAsync(ct);
        }

        return Result<UrlClickDto>.Ok(new UrlClickDto()
        {
            Text = rulesText,
            Data = new ShortUrlClickData
            {
                StudioName = currentTenantService.CurrentTenant.TenantName,
                CustomerName = customerName,
                AcceptedTime = accepted?.CreationTime.ToShamsiWithTime(),
                Accepted = accepted != null
            }
        });

    }
    private async Task<Result<UrlClickDto>> PaymentDetailsAsync(
        Domain.Entities.ShortUrl shortUrl,
        CancellationToken ct)
    {
        var json = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);

        var family = await uow.Families
            .Where(x => x.Id == json.FamilyId)
            .Select(x => new { x.Title })
            .SingleOrDefaultAsync(ct);

        if (family == null)
        {
            return Result<UrlClickDto>.Failed("اطلاعات خانواده یافت نشد!");
        }


        var person = await uow.Persons
            .Where(x => x.Id == json.PersonId)
            .Select(x => new { x.Mobile })
            .SingleOrDefaultAsync(ct);

        if (person == null)
        {
            return Result<UrlClickDto>.Failed("اطلاعات شخص پرداخت کننده یافت نشد!");
        }

        //var money = new IranianMoney(json.IsToman);

        //return Result<UrlClickDto>.Ok(new UrlClickDto
        //{
        //    Price = json.Price,
        //    Title = family.Title,
        //    PriceUnitText = money.CurrencyText,
        //    Data = new ShortUrlClickData
        //    {
        //        AcceptRulesBeforePay = json.AcceptRulesBeforePay
        //    }
        //});


        return null;
    }
}