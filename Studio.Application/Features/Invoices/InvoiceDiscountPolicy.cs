using Studio.Domain.Enums;

namespace Studio.Application.Features.Invoices;

/// <summary>
/// Invoice discount rules shared by CreateInvoice and UpdateInvoice (SEC-F01).
/// <list type="bullet">
/// <item>The discount is a percent (0–100) <b>or</b> an absolute amount (≥ 0); either way it can never exceed the
/// invoice total, so the final price and the ledger credit cannot go negative.</item>
/// <item>For non-admins every discount — percent or amount — is turned into an effective percent of the total and
/// compared with the user-role's allowance (<c>DataPermission</c>, category ProjectType).</item>
/// <item>Allowance for an invoice of a project: the <b>strictest</b> allowance over the project's types; a type without
/// a permission row allows 0%; a type with <c>CanView = false</c> forbids discounting.</item>
/// <item>Allowance for an invoice without a project: the user-role's highest ProjectType allowance (0% if none) — the
/// old code did not check these at all.</item>
/// </list>
/// </summary>
public static class InvoiceDiscountPolicy
{
    /// <summary>The discount amount the invoice gets: percent wins when set, as the handlers always did.</summary>
    public static decimal DiscountAmount(decimal sumPrice, decimal discountPercent, decimal discountPrice)
        => discountPercent > 0 ? sumPrice * discountPercent / 100 : discountPrice;

    public static Result Check(decimal sumPrice, decimal discountPercent, decimal discountPrice, bool isAdmin, decimal maxAllowedPercent)
    {
        if (discountPercent < 0 || discountPercent > 100)
            return Result.Invalid("درصد تخفیف باید بین 0 تا 100 باشد");
        if (discountPrice < 0)
            return Result.Invalid("مبلغ تخفیف نمی تواند کمتر از صفر باشد");

        var amount = DiscountAmount(sumPrice, discountPercent, discountPrice);
        if (amount > sumPrice)
            return Result.Invalid("مبلغ تخفیف نمی‌تواند بیشتر از جمع فاکتور باشد");

        if (isAdmin || amount == 0)
            return Result.Ok();

        var effectivePercent = sumPrice == 0 ? 100 : amount * 100 / sumPrice;
        return effectivePercent <= maxAllowedPercent
            ? Result.Ok()
            : Result.Forbidden($"حداکثر اعمال تخفیف مجاز برای شما {maxAllowedPercent:0.##}% می باشد");
    }

    /// <summary>The user-role's discount allowance for an invoice of <paramref name="projectId"/> (see class remarks).</summary>
    public static async Task<Result<decimal>> MaxAllowedPercentAsync(
        IStudioUnitOfWork uow, long userRoleId, long? projectId, CancellationToken ct)
    {
        var allowances = await uow.DataPermissions
            .AsNoTracking()
            .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
            .Select(x => new { x.RowId, x.CanView, x.DiscountPercent })
            .ToListAsync(ct);

        var projectTypeIds = projectId == null
            ? []
            : await uow.ProjectProjectTypes
                .Where(x => x.ProjectId == projectId)
                .Select(x => x.ProjectTypeId)
                .Distinct()
                .ToListAsync(ct);

        if (projectTypeIds.Count == 0)
        {
            var best = allowances.Where(x => x.CanView).Select(x => x.DiscountPercent ?? 0).DefaultIfEmpty(0).Max();
            return Result<decimal>.Ok(best);
        }

        decimal strictest = decimal.MaxValue;
        foreach (var typeId in projectTypeIds)
        {
            var row = allowances.FirstOrDefault(x => x.RowId == typeId);
            if (row is { CanView: false })
                return Result<decimal>.Forbidden("شما مجوز ثبت تخفیف برای این نوع پروژه را ندارید!");
            strictest = Math.Min(strictest, row?.DiscountPercent ?? 0);
        }
        return Result<decimal>.Ok(strictest);
    }
}
