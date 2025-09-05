namespace Studio.Application.Features.Payments.Commands.DeletePayment;

public record DeletePaymentCommand(long Id) : IRequest<Result>;