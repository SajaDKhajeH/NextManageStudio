using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Cheques.Commands.DeleteCheque;

/// <summary>Soft-deletes a cheque registered by mistake. A cleared cheque has a payment behind it and cannot be deleted.</summary>
public class DeleteChequeCommand : IRequest<Result>
{
    public long ChequeId { get; set; }
    public int? ExpectedVersion { get; set; }
    public string Reason { get; set; }
}

public class DeleteChequeCommandValidator : AbstractValidator<DeleteChequeCommand>
{
    public DeleteChequeCommandValidator()
    {
        RuleFor(x => x.ChequeId).GreaterThan(0);
        RuleFor(x => x.ExpectedVersion).NotNull().WithMessage("نسخه چک مشخص نیست؛ فهرست را بارگذاری مجدد کنید");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("دلیل حذف چک الزامی است").MaximumLength(1000);
    }
}

public class DeleteChequeCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<DeleteChequeCommand, Result>
{
    public Task<Result> Handle(DeleteChequeCommand request, CancellationToken ct)
        => ChequeWrite.RunAsync(uow, tenantService.CurrentTenant.TenantId, request.ChequeId, request.ExpectedVersion, (cheque, _) =>
        {
            if (!cheque.IsDeletable)
                return Task.FromResult(Result.Invalid("چک وصول‌شده قابل حذف نیست؛ برای برگشت مبلغ از سند مالی استفاده کنید"));

            cheque.Touch();
            uow.ChequeHistories.Add(ChequeRules.History(cheque, ChequeHistoryActions.Delete, request.Reason,
                [new ChequeChangeDto { Field = "deleted", OldValue = "false", NewValue = "true" }]));
            uow.Cheques.Remove(cheque); // soft delete (interceptor) — history stays
            return Task.FromResult(Result.Ok("چک حذف شد"));
        }, ct);
}
