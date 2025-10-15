using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Shared.Constants;
using System.Text.Json;

namespace Studio.Application.Features.ShortUrl.Commands;

public class UrlClickCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow
    ) : IRequestHandler<UrlClickCommand, Result<UrlClickDto>>
{
    public async Task<Result<UrlClickDto>> Handle(UrlClickCommand request, CancellationToken cancellationToken)
    {
        var shortUrl = await uow.ShortUrls
            .Where(x => x.Token == request.Token)
            .SingleOrDefaultAsync(cancellationToken);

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

        var merchentCode = await uow.Settings
                .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.MerchentCode)
                .Select(x => x.Value)
                .SingleOrDefaultAsync(cancellationToken);

        if (string.IsNullOrEmpty(merchentCode))
        {
            return Result<UrlClickDto>.Failed("مرچنت کد یافت نشد!!!");
        }



        shortUrl.LastClickJsonInfo = JsonSerializer.Serialize(request.ClickInfo);
        shortUrl.UsedAt = DateTime.UtcNow;

        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
        {
            return Result<UrlClickDto>.Failed(result.Message);
        }

        var json = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);

        var family = await uow.Families
            .Where(x => x.Id == json.FamilyId)
            .Select(x => new { x.Title })
            .SingleOrDefaultAsync(cancellationToken);

        if (family == null)
        {
            return Result<UrlClickDto>.Failed("اطلاعات خانواده یافت نشد!");
        }


        var person = await uow.Persons
            .Where(x => x.Id == json.PersonId)
            .Select(x => new { x.Mobile })
            .SingleOrDefaultAsync(cancellationToken);

        if (person == null)
        {
            return Result<UrlClickDto>.Failed("اطلاعات شخص پرداخت کننده یافت نشد!");
        }

        bool isPaid = await uow.OnlinePayments
            .Where(x => x.ShortUrlId == shortUrl.Id && x.VerifiedSuccess)
            .AnyAsync(cancellationToken);

        if (isPaid)
        {
            return Result<UrlClickDto>.Failed("بدهی قبلا پرداخت شده");
        }

        return Result<UrlClickDto>.Ok(new UrlClickDto
        {
            Price = json.Price,
            Title = family.Title,
            PriceUnitText = json.IsToman ? "تومان" : "ریال"
        });
    }
}
