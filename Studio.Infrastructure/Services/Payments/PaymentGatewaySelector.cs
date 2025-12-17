using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Services.Payments.PG.NovinArian;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal;
using Studio.Shared.Constants;

namespace Studio.Infrastructure.Services.Payments
{
    public class PaymentGatewaySelector : IPaymentGatewaySelector
    {
        private readonly ICurrentTenantService _tenantService;
        private readonly IStudioUnitOfWork _uow;
        private readonly NovinPaymentGateway _novin;
        private readonly ZarinpalPaymentGateway _zarinpal;

        public PaymentGatewaySelector(
            ICurrentTenantService tenantService,
            IStudioUnitOfWork uow,
            NovinPaymentGateway novin,
            ZarinpalPaymentGateway zarinpal)
        {
            _tenantService = tenantService;
            _uow = uow;
            _novin = novin;
            _zarinpal = zarinpal;
        }

        public IPaymentGateway GetCurrentGateway()
        {
            int tenantId = _tenantService.CurrentTenant.TenantId;

            var gateway = _uow.Settings
                .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.PaymentGatewayName)
                .Select(x => x.Value)
                .SingleOrDefault();

            return gateway switch
            {
                "Novin" => _novin,
                "Zarinpal" => _zarinpal,
                _ => throw new Exception("درگاه پرداخت برای این تننت تنظیم نشده")
            };
        }
    }
}