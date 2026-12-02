using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Cheques.Commands.UpdateCheque;

/// <summary>Corrects a cheque's details. Only Pending/Bounced cheques (the amount only once its payment is reversed, i.e. Bounced); every changed field is recorded in the history.</summary>
public class UpdateChequeCommand : IRequest<Result>
{
    public long ChequeId { get; set; }
    public int? ExpectedVersion { get; set; }
    public decimal Amount { get; set; }
    public string OwnerName { get; set; }
    public string BankName { get; set; }
    public string BranchName { get; set; }
    public string CheckNumber { get; set; }
    public string DueDate { get; set; }
    public string Description { get; set; }
}

public class UpdateChequeCommandValidator : AbstractValidator<UpdateChequeCommand>
{
    public UpdateChequeCommandValidator()
    {
        RuleFor(x => x.ChequeId).GreaterThan(0);
        RuleFor(x => x.ExpectedVersion).NotNull().WithMessage("نسخه چک مشخص نیست؛ فهرست را بارگذاری مجدد کنید");
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("مبلغ چک باید بزرگ‌تر از صفر باشد")
            .LessThanOrEqualTo(ChequeRules.MaxAmount).WithMessage("مبلغ چک بیش از حد مجاز است")
            .Must(a => a == decimal.Truncate(a)).WithMessage("مبلغ چک باید عدد صحیح باشد");
        RuleFor(x => x.CheckNumber).NotEmpty().WithMessage("شماره چک الزامی است").MaximumLength(30);
        RuleFor(x => x.BankName).NotEmpty().WithMessage("بانک الزامی است").MaximumLength(100);
        RuleFor(x => x.OwnerName).NotEmpty().WithMessage("صاحب چک الزامی است").MaximumLength(200);
        RuleFor(x => x.BranchName).MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DueDate).Must(d => ChequeRules.NormalizeDate(d) != null).WithMessage("تاریخ سررسید معتبر نیست");
    }
}

public class UpdateChequeCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<UpdateChequeCommand, Result>
{
    public Task<Result> Handle(UpdateChequeCommand request, CancellationToken ct)
        => ChequeWrite.RunAsync(uow, tenantService.CurrentTenant.TenantId, request.ChequeId, request.ExpectedVersion, (cheque, _) =>
        {
            if (!cheque.IsEditable)
                return Task.FromResult(Result.Invalid(cheque.Status == ChequeStatuses.Cleared
                    ? "چک وصول‌شده قابل ویرایش نیست؛ اصلاح باید با سند مالی جداگانه انجام شود"
                    : "چک عودت‌داده‌شده قابل ویرایش نیست"));

            // The amount is what the customer's payment was booked for; change it only while no payment is active.
            if (cheque.HasActivePayment && request.Amount != cheque.Amount)
                return Task.FromResult(Result.Invalid("مبلغ چک پس از ثبت پرداخت قابل ویرایش نیست؛ چک را حذف و با مبلغ صحیح دوباره ثبت کنید"));

            var before = ChequeRules.Snapshot(cheque);
            cheque.Amount = request.Amount;
            cheque.OwnerName = request.OwnerName.Trim();
            cheque.BankName = request.BankName.Trim();
            cheque.BranchName = request.BranchName?.Trim();
            cheque.CheckNumber = request.CheckNumber.Trim();
            cheque.DueDate = ChequeRules.NormalizeDate(request.DueDate);
            cheque.Description = request.Description?.Trim();

            var changes = ChequeRules.Diff(before, ChequeRules.Snapshot(cheque));
            if (changes.Count == 0)
                return Task.FromResult(Result.Invalid("تغییری در اطلاعات چک داده نشده است"));

            cheque.Touch();
            uow.ChequeHistories.Add(ChequeRules.History(cheque, ChequeHistoryActions.Edit, null, changes));
            return Task.FromResult(Result.Ok("اطلاعات چک ویرایش شد"));
        }, ct);
}
