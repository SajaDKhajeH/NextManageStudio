namespace Studio.Application.Common.Interfaces;

public interface IPaymentGatewaySelector
{
    IPaymentGateway GetGateway(string name);
}