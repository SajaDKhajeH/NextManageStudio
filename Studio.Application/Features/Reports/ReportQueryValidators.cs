using FluentValidation;
using Studio.Application.Features.Reports.Queries.GetAppointmentsReport;
using Studio.Application.Features.Reports.Queries.GetChequesReport;
using Studio.Application.Features.Reports.Queries.GetExpensesReport;
using Studio.Application.Features.Reports.Queries.GetInvoicesReport;
using Studio.Application.Features.Reports.Queries.GetPaymentsReport;
using Studio.Application.Features.Reports.Queries.GetProductionReport;
using Studio.Application.Features.Reports.Queries.GetTrackingReport;

namespace Studio.Application.Features.Reports;

/// <summary>Year / month / paging / search rules every report shares. Concrete subclasses exist because validators are discovered per closed type.</summary>
public abstract class ReportQueryValidator<T> : AbstractValidator<T> where T : ReportQueryBase
{
    protected ReportQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(ReportRules.MinYear, ReportRules.MaxYear).WithMessage("سال گزارش معتبر نیست");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue).WithMessage("ماه گزارش معتبر نیست");
        RuleFor(x => x.PageIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, ReportRules.MaxPageSize);
        RuleFor(x => x.SearchText).MaximumLength(100);
    }

    /// <summary>An optional text filter that must be one of the known option texts (empty = no filter).</summary>
    protected static void OneOf(AbstractValidator<T> validator, System.Linq.Expressions.Expression<Func<T, string>> property, string[] allowed, string message)
        => validator.RuleFor(property).Must(v => string.IsNullOrEmpty(v) || allowed.Contains(v)).WithMessage(message);
}

public class GetInvoicesReportQueryValidator : ReportQueryValidator<GetInvoicesReportQuery>
{
    public GetInvoicesReportQueryValidator() => OneOf(this, x => x.PaymentStatus, ReportRules.PaymentStatuses, "وضعیت مالی معتبر نیست");
}

public class GetPaymentsReportQueryValidator : ReportQueryValidator<GetPaymentsReportQuery> { }

public class GetExpensesReportQueryValidator : ReportQueryValidator<GetExpensesReportQuery> { }

public class GetAppointmentsReportQueryValidator : ReportQueryValidator<GetAppointmentsReportQuery>
{
    public GetAppointmentsReportQueryValidator() => OneOf(this, x => x.Status, ReportRules.AppointmentStatuses, "وضعیت نوبت معتبر نیست");
}

public class GetProductionReportQueryValidator : ReportQueryValidator<GetProductionReportQuery>
{
    public GetProductionReportQueryValidator()
    {
        OneOf(this, x => x.Type, ReportRules.ProductionTypes, "نوع آماده‌سازی معتبر نیست");
        OneOf(this, x => x.Stage, ReportRules.ProductionStages, "مرحله معتبر نیست");
    }
}

public class GetChequesReportQueryValidator : ReportQueryValidator<GetChequesReportQuery>
{
    public GetChequesReportQueryValidator()
    {
        OneOf(this, x => x.Status, ReportRules.ChequeStatuses, "وضعیت چک معتبر نیست");
        RuleFor(x => x.Bank).MaximumLength(100);
    }
}

public class GetTrackingReportQueryValidator : ReportQueryValidator<GetTrackingReportQuery>
{
    public GetTrackingReportQueryValidator()
    {
        OneOf(this, x => x.Status, ReportRules.TrackStatuses, "وضعیت پیگیری معتبر نیست");
        OneOf(this, x => x.Result, ReportRules.TrackResults, "نتیجه پیگیری معتبر نیست");
    }
}
