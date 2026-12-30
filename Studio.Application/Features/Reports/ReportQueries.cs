using FluentValidation;
using Studio.Application.Features.StaffPay;

namespace Studio.Application.Features.Reports;

/// <summary>The filter every section shares.</summary>
/// <param name="From">First day, "1405/10/01".</param>
/// <param name="To">Last day, included.</param>
public abstract record ReportFilter
{
    public string From { get; init; }
    public string To { get; init; }
    public ReportCompare Compare { get; init; }
    public long? LocationId { get; init; }

    /// <summary>Only after validation.</summary>
    public ReportAsk Ask()
    {
        var period = new ReportPeriod(StaffPayText.Day(From), StaffPayText.Day(To));
        return new ReportAsk(new ReportScope(period, LocationId), period.Comparison(Compare, ReportRules.Today()));
    }
}

public abstract class ReportFilterValidator<T> : AbstractValidator<T> where T : ReportFilter
{
    protected ReportFilterValidator()
    {
        RuleFor(x => x).Custom((x, context) =>
        {
            var (from, to) = (StaffPayText.Day(x.From), StaffPayText.Day(x.To));
            if (from == null || to == null)
                context.AddFailure(nameof(x.From), "تاریخ شروع و پایان بازه را درست وارد کنید");
            else if (string.CompareOrdinal(from, to) > 0)
                context.AddFailure(nameof(x.To), "پایان بازه نباید قبل از شروع آن باشد");
            else if (new ReportPeriod(from, to).Days > ReportRules.MaxDays)
                context.AddFailure(nameof(x.To), "بازهٔ گزارش حداکثر سه سال است");
        });
        RuleFor(x => x.Compare).IsInEnum().WithMessage("نوع مقایسه درست نیست");
    }
}

public sealed record GetReportOptionsQuery : IRequest<Result<ReportOptionsDto>>;
public sealed record GetReportSummaryQuery : ReportFilter, IRequest<Result<ReportSummaryDto>>;
public sealed record GetReportFinanceQuery : ReportFilter, IRequest<Result<ReportFinanceDto>>;
public sealed record GetReportProjectsQuery : ReportFilter, IRequest<Result<ReportProjectsDto>>;
public sealed record GetReportAppointmentsQuery : ReportFilter, IRequest<Result<ReportAppointmentsDto>>;
public sealed record GetReportStaffQuery : ReportFilter, IRequest<Result<ReportStaffDto>>;

/// <summary>One page of the list behind a figure.</summary>
public sealed record GetReportRowsQuery : ReportFilter, IRequest<Result<ReportRowsDto>>
{
    public ReportList List { get; init; }
    public string Key { get; init; }
    public string Search { get; init; }
    /// <summary>From 1.</summary>
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>How the profit of one project is made up.</summary>
public sealed record GetProjectProfitQuery(long Id) : IRequest<Result<ReportProfitDetailDto>>;

public sealed class GetReportSummaryQueryValidator : ReportFilterValidator<GetReportSummaryQuery>;
public sealed class GetReportFinanceQueryValidator : ReportFilterValidator<GetReportFinanceQuery>;
public sealed class GetReportProjectsQueryValidator : ReportFilterValidator<GetReportProjectsQuery>;
public sealed class GetReportAppointmentsQueryValidator : ReportFilterValidator<GetReportAppointmentsQuery>;
public sealed class GetReportStaffQueryValidator : ReportFilterValidator<GetReportStaffQuery>;

public sealed class GetReportRowsQueryValidator : ReportFilterValidator<GetReportRowsQuery>
{
    public GetReportRowsQueryValidator()
    {
        RuleFor(x => x.List).IsInEnum().WithMessage("این فهرست وجود ندارد");
        RuleFor(x => x.Page).InclusiveBetween(1, 100_000).WithMessage("شمارهٔ صفحه درست نیست");
        RuleFor(x => x.PageSize).InclusiveBetween(1, ReportRules.MaxPageSize).WithMessage("تعداد ردیف صفحه درست نیست");
        RuleFor(x => x.Search).MaximumLength(100).WithMessage("متن جستجو خیلی بلند است");
        RuleFor(x => x.Key).MaximumLength(30).WithMessage("این فهرست وجود ندارد");
    }
}

public sealed class ReportQueryHandlers(ReportBuilder reports) :
    IRequestHandler<GetReportOptionsQuery, Result<ReportOptionsDto>>,
    IRequestHandler<GetReportSummaryQuery, Result<ReportSummaryDto>>,
    IRequestHandler<GetReportFinanceQuery, Result<ReportFinanceDto>>,
    IRequestHandler<GetReportProjectsQuery, Result<ReportProjectsDto>>,
    IRequestHandler<GetReportAppointmentsQuery, Result<ReportAppointmentsDto>>,
    IRequestHandler<GetReportStaffQuery, Result<ReportStaffDto>>,
    IRequestHandler<GetReportRowsQuery, Result<ReportRowsDto>>,
    IRequestHandler<GetProjectProfitQuery, Result<ReportProfitDetailDto>>
{
    public async Task<Result<ReportOptionsDto>> Handle(GetReportOptionsQuery request, CancellationToken ct) => Result<ReportOptionsDto>.Ok(await reports.OptionsAsync(ct));
    public async Task<Result<ReportSummaryDto>> Handle(GetReportSummaryQuery request, CancellationToken ct) => Result<ReportSummaryDto>.Ok(await reports.SummaryAsync(request.Ask(), ct));
    public async Task<Result<ReportFinanceDto>> Handle(GetReportFinanceQuery request, CancellationToken ct) => Result<ReportFinanceDto>.Ok(await reports.FinanceAsync(request.Ask(), ct));
    public async Task<Result<ReportProjectsDto>> Handle(GetReportProjectsQuery request, CancellationToken ct) => Result<ReportProjectsDto>.Ok(await reports.ProjectsAsync(request.Ask(), ct));
    public async Task<Result<ReportAppointmentsDto>> Handle(GetReportAppointmentsQuery request, CancellationToken ct) => Result<ReportAppointmentsDto>.Ok(await reports.AppointmentsAsync(request.Ask(), ct));
    public async Task<Result<ReportStaffDto>> Handle(GetReportStaffQuery request, CancellationToken ct) => Result<ReportStaffDto>.Ok(await reports.StaffAsync(request.Ask(), ct));

    public async Task<Result<ReportRowsDto>> Handle(GetReportRowsQuery request, CancellationToken ct)
        => Result<ReportRowsDto>.Ok(await reports.ListAsync(new ReportListRequest(request.List, request.Ask().Scope, request.Key, request.Search, (request.Page - 1) * request.PageSize, request.PageSize), ct));

    public async Task<Result<ReportProfitDetailDto>> Handle(GetProjectProfitQuery request, CancellationToken ct)
        => await reports.ProfitDetailAsync(request.Id, ct) is { } detail ? Result<ReportProfitDetailDto>.Ok(detail) : Result<ReportProfitDetailDto>.NotFound("پروژه پیدا نشد");
}
