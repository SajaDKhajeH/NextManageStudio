using Microsoft.EntityFrameworkCore.Metadata;
using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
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
            if (DateTime.UtcNow > shortUrl.ExpiresAt)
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
            var merchentCode = await uow.Settings
                .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.MerchentCode)
                .Select(x => x.Value)
                .SingleOrDefaultAsync(ct);

            if (string.IsNullOrEmpty(merchentCode))
            {
                return Result<UrlClickDto>.Failed("مرچنت کد یافت نشد!!!");
            }
        }


        shortUrl.LastClickJsonInfo = JsonSerializer.Serialize(request.ClickInfo);
        shortUrl.UsedAt = DateTime.UtcNow;

        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
        {
            return Result<UrlClickDto>.Failed(result.Message);
        }

        Result<UrlClickDto> res;

        if (shortUrl.ShortUrlType == ShortUrlTypes.Payment)
        {
            res = await PaymentDetailsAsync(shortUrl, ct);
            var json = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);
            res.Data.Type = ShortUrlTypes.Payment.ToString();
            if (res.Data?.Data?.AcceptRulesBeforePay ?? false)
            {
                var ruleRes = await RulesAcceptanceAsync(new ShortUrlProjectRuleInfo
                {
                    CustomerId = json.PersonId,
                    ProjectId = json.ProjectId ?? 0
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
        var project = await uow.Projects
    //.Include(x => x.ProjectType)
    .Where(x => x.Id == json.ProjectId)
    .Select(x => new
    {
        x.ProjectTypeId,
        //ProjectTypeTitle = x.ProjectType.Title,
    })
    .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result<UrlClickDto>.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        var rulesText = await uow.Items
            .Where(x => x.Id == project.ProjectTypeId)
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


        var accepted = await uow.ProjectAcceptedRules
         .Where(x => x.ProjectId == json.ProjectId && x.CustomerId == json.CustomerId)
         .Select(x => new { x.CreationTime })
         .FirstOrDefaultAsync(ct);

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
    private async Task<Result<UrlClickDto>> PaymentDetailsAsync(Domain.Entities.ShortUrl shortUrl, CancellationToken ct)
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

        bool isPaid = await uow.OnlinePayments
            .Where(x => x.ShortUrlId == shortUrl.Id && x.VerifiedSuccess)
            .AnyAsync(ct);

        if (isPaid)
        {
            return Result<UrlClickDto>.Failed("بدهی قبلا پرداخت شده");
        }

        var money = new IranianMoney(json.IsToman);

        return Result<UrlClickDto>.Ok(new UrlClickDto
        {
            Price = json.Price,
            Title = family.Title,
            PriceUnitText = money.CurrencyText,
            Data = new ShortUrlClickData
            {
                AcceptRulesBeforePay = json.AcceptRulesBeforePay
            }
        });
    }
}