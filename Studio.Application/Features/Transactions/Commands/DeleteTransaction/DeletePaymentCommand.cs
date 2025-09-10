namespace Studio.Application.Features.Transactions.Commands.DeletePayment;

public record DeletePaymentCommand(long Id) : IRequest<Result>;