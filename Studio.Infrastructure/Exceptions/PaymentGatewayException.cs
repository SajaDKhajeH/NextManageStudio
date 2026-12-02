namespace Studio.Infrastructure.Exceptions;

internal class PaymentGatewayException : Exception
{
    public PaymentGatewayException(string message) : base(message)
    {
    }
}
