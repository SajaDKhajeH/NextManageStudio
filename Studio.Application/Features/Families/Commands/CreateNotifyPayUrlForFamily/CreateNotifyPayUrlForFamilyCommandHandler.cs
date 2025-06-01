using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Costs.Commands.CreateCost;
using Studio.Domain.Entities;
using Studio.Domain.NotifyHelper;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;
using static System.Net.Mime.MediaTypeNames;

namespace Studio.Application.Features.Families.Commands.CreateNotifyPayUrlForFamily;

public class CreateNotifyPayUrlForFamilyCommandHandler(IStudioUnitOfWork uow, ITenantService tenantService) : IRequestHandler<CreateNotifyPayUrlForFamilyCommand, Result>
{
    public async Task<Result> Handle(CreateNotifyPayUrlForFamilyCommand request, CancellationToken cancellationToken)
    {
        var family = await uow.Families
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.Title,
                x.FatherId,
                x.MotherId
            }).SingleAsync(cancellationToken);

        string url = uow.Tenants.
            Where(x => x.Id == tenantService.CurrentTenant.TenantId)
            .Select(x => x.WebsiteUrl)
            .Single();

        url = $"{url}/pay?k={Guid.NewGuid()}";
        var text = request.NotifyText
            .Replace(Constants.Keys.FamilyTitle, family.Title)
            .Replace(Constants.Keys.Price, request.Price.ToPersianPrice())
            .Replace(Constants.Keys.Url, url);

        var notification = new Notification
        {
            Text = text,
            SentAt = DateTime.UtcNow,
            IsSms = true,
            IsEmail = false
        };
        if (request.SendToFather && family.FatherId.HasValue)
        {
            var fatherNotif = notification.Clone();
            fatherNotif.PersonId = family.FatherId.Value;
            uow.Notifications.Add(fatherNotif);
        }
        if (request.SendToMother && family.MotherId.HasValue)
        {
            var motherNotif = notification.Clone();
            motherNotif.PersonId = family.MotherId.Value;
            uow.Notifications.Add(motherNotif);
        }
        return await uow.SaveChangesAsync(cancellationToken);
    }
}
