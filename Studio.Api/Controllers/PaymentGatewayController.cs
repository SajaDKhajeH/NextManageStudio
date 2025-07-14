using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Payments.Commands.CreatePayment;

namespace Studio.Api.Controllers
{
    public class PaymentGatewayController : BaseController
    {
        IPaymentGateway _pg;
        public PaymentGatewayController(IPaymentGateway paymentGateway)
        {
            _pg = paymentGateway;
        }
        public class GotoGatewayModel
        {

        }
        [HttpPost]
        public async Task<ActionResult<Result<string>>> GotoGateway([FromBody] GotoGatewayModel command)
        {
            var res = await _pg.BeginAsync(new
            {
                merchant_id = "47d44381-3c7d-4f68-a339-e10f98eba29b",
                amount = 500000.ToString(),
                callback_url = "https://lims.nscom.ir",
                description = "model.Description",
                metadata = new
                {
                    mobile = "09132391801"
                }
            });
            return Result<string>.Ok(res.Data.ResponseContent);
        }
    }
}
