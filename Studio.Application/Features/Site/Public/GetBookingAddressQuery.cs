using Studio.Application.Common.Interfaces;
using Studio.Application.Features.TenantFeatures;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Site.Public;

/// <summary>Where the studio's customers book online, for the button on the studio's own website (<c>GET api/site/booking-address</c>).</summary>
public record GetBookingAddressQuery : IRequest<Result<BookingAddressDto>>;

/// <param name="Url">Scheme and host; <c>null</c> when there is nothing to send a customer to.</param>
public sealed record BookingAddressDto(string Url);

public class GetBookingAddressQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenant)
    : IRequestHandler<GetBookingAddressQuery, Result<BookingAddressDto>>
{
    public async Task<Result<BookingAddressDto>> Handle(GetBookingAddressQuery request, CancellationToken ct)
    {
        // The gates of the booking website itself: a button must not lead to a closed one.
        if (!await TenantFeatureStore.IsEnabledAsync(uow, TenantFeatureKeys.BookingWebsite, ct) || !await SiteGate.IsOpenAsync(uow, ct))
            return Result<BookingAddressDto>.Ok(new BookingAddressDto(null));

        var id = tenant.CurrentTenant.TenantId;
        var stored = await uow.Tenants.AsNoTracking().Where(x => x.Id == id).Select(x => x.BookingUrl).SingleOrDefaultAsync(ct);
        return Result<BookingAddressDto>.Ok(new BookingAddressDto(
            WebsiteHost.IsNone(stored) ? null : TenantOrigin.Normalize(stored, "https")));
    }
}
