namespace Studio.Application.Common.Interfaces
{
    public interface IPaymentGatewaySelector
    {
        IPaymentGateway GetCurrentGateway();
    }
}