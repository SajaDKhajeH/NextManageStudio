using FluentValidation;

namespace Studio.Application.Features.Reports;

public enum ReportSection : byte { Summary = 1, Finance = 2, Projects = 3, Appointments = 4, Staff = 5 }

/// <summary>The section that is open, with every list behind it, as an Excel file.</summary>
public sealed record ExportReportQuery : ReportFilter, IRequest<Result<byte[]>>
{
    public ReportSection Section { get; init; }
}

public sealed class ExportReportQueryValidator : ReportFilterValidator<ExportReportQuery>
{
    public ExportReportQueryValidator() => RuleFor(x => x.Section).IsInEnum().WithMessage("این بخش وجود ندارد");
}

public sealed class ExportReportQueryHandler(ReportBuilder reports, IReportExporter exporter) : IRequestHandler<ExportReportQuery, Result<byte[]>>
{
    public async Task<Result<byte[]>> Handle(ExportReportQuery request, CancellationToken ct)
    {
        var ask = request.Ask();
        return Result<byte[]>.Ok(exporter.Export(request.Section switch
        {
            ReportSection.Finance => await FinanceAsync(ask, ct),
            ReportSection.Projects => await ProjectsAsync(ask, ct),
            ReportSection.Appointments => await AppointmentsAsync(ask, ct),
            ReportSection.Staff => await StaffAsync(ask, ct),
            _ => await SummaryAsync(ask, ct)
        }));
    }

    private async Task<List<ReportSheet>> SummaryAsync(ReportAsk ask, CancellationToken ct)
    {
        var x = await reports.SummaryAsync(ask, ct);
        return
        [
            Figures(x.Header,
            [
                .. Money(x.Money, x.Header.Currency), ($"سود پروژه‌ها ({x.Header.Currency})", x.Profit), ("پروژهٔ با هزینهٔ ناقص", Only(x.IncompleteProjects)), ("پروژهٔ تازه", x.NewProjects),
                ("پروژهٔ تمام‌شده", Only(x.FinishedProjects)), ("نوبت انجام‌شده", x.Appointments), ("نوبت لغوشده", Only(x.Canceled)), ("کار برگشت‌خورده", Only(x.Returns)), ("از آن‌ها اصلاحیه", Only(x.Corrections)),
                ("کار عقب‌افتاده (امروز)", Only(x.OverdueWorks.Sum(w => w.Count))), ("مشتری بدهکار (امروز)", Only(x.DebtorCount)), ($"جمع بدهی (امروز، {x.Header.Currency})", Only(x.DebtSum)),
                ("چک سررسیدگذشته (امروز)", Only(x.OverdueChequeCount)), ($"جمع چک سررسیدگذشته (امروز، {x.Header.Currency})", Only(x.OverdueChequeSum))
            ]),
            new("ماه به ماه", ["ماه", $"فروش ({x.Header.Currency})", $"دریافتی ({x.Header.Currency})"], [.. x.Months.Select(m => new object[] { m.Month, m.Sales, m.Received })])
        ];
    }

    private async Task<List<ReportSheet>> FinanceAsync(ReportAsk ask, CancellationToken ct)
    {
        var x = await reports.FinanceAsync(ask, ct);
        var money = x.Header.Currency;
        return
        [
            Figures(x.Header, Money(x.Money, money)),
            Shares("روش دریافت", "روش", x.Methods, money), Shares("نوع هزینه", "نوع هزینه", x.ExpenseTypes, money),
            new("وضعیت چک‌ها", ["وضعیت", "تعداد", $"مبلغ ({money})"], [.. x.Cheques.Select(c => new object[] { c.Label, c.Count, c.Sum })]),
            await ListAsync("فاکتورها", ReportList.Sales, ask, ["مشتری", "شرح", "تاریخ", $"مبلغ بدون مالیات ({money})"], r => [r.Name, r.Detail, r.Date, r.Amount], ct),
            await ListAsync("دریافت‌ها", ReportList.Receipts, ask, ["مشتری", "روش", "تاریخ", "ثبت‌کننده", $"مبلغ ({money})"], r => [r.Name, r.Detail, r.Date, r.Person, r.Amount], ct),
            await ListAsync("عودت‌ها", ReportList.Refunds, ask, ["مشتری", "شرح", "تاریخ", "ثبت‌کننده", $"مبلغ ({money})"], r => [r.Name, r.Detail, r.Date, r.Person, r.Amount], ct),
            await ListAsync("هزینه‌ها", ReportList.Expenses, ask, ["نوع", "شرح", "تاریخ", "پرداخت‌کننده", $"مبلغ ({money})"], r => [r.Name, r.Detail, r.Date, r.Person, r.Amount], ct),
            await ListAsync("بدهکاران امروز", ReportList.Debtors, ask, ["مشتری", "آخرین فاکتور", $"بدهی ({money})"], r => [r.Name, r.Date, r.Amount], ct)
        ];
    }

    private async Task<List<ReportSheet>> ProjectsAsync(ReportAsk ask, CancellationToken ct)
    {
        var x = await reports.ProjectsAsync(ask, ct);
        var money = x.Header.Currency;
        return
        [
            Figures(x.Header,
            [
                ("پروژهٔ تازه", x.New), ("پروژهٔ تمام‌شده", x.Finished), ("پروژهٔ ناموفق", x.Failed), ("پروژهٔ در جریان (امروز)", Only(x.Active)), ($"سود پروژه‌ها ({money})", x.Profit),
                ("پروژهٔ با هزینهٔ ناقص", Only(x.IncompleteProjects))
            ]),
            new("سود هر نوع پروژه", ["نوع پروژه", "تعداد", $"فاکتور ({money})", $"دستمزد ({money})", $"تجهیزات ({money})", $"هزینهٔ وصل‌شده ({money})", $"سود ({money})"],
                [.. x.Types.Append(x.Total).Select(t => new object[] { t.Title, t.Count, t.Invoiced, t.Wages, t.Equipment, t.Expenses, t.Profit })]),
            new("سود هر پروژه", ["مشتری", "کد", "نوع", "تاریخ فاکتور", $"فاکتور ({money})", $"هزینه‌ها ({money})", $"سود ({money})", "وضعیت هزینه"],
                [.. x.Projects.Select(p => new object[] { p.Customer, p.Code, p.Type, p.Date, p.Invoiced, p.Costs, p.Profit, p.Complete ? "کامل" : "ناقص" })]),
            await ListAsync("هزینه‌های ناقص", ReportList.IncompleteProjects, ask, ["مشتری", "چه چیزی کم است", "تاریخ فاکتور"], r => [r.Name, r.Detail, r.Date], ct),
            await ListAsync("برگشت‌ها", ReportList.Returns, ask, ["مشتری", "شرح", "تاریخ", "مسئول کار", "نوع"], r => [r.Name, r.Detail, r.Date, r.Person, r.Flag ? "اصلاحیه" : "برگشت"], ct),
            await ListAsync("کارهای عقب‌افتاده", ReportList.Overdue, ask, ["مشتری", "کار", "تاریخ تحویل", "مسئول"], r => [r.Name, r.Detail, r.Date, r.Person], ct),
            await ListAsync("پروژه‌های ناموفق", ReportList.FailedProjects, ask, ["مشتری", "دلیل و نوع", "تاریخ ثبت"], r => [r.Name, r.Detail, r.Date], ct)
        ];
    }

    private async Task<List<ReportSheet>> AppointmentsAsync(ReportAsk ask, CancellationToken ct)
    {
        var x = await reports.AppointmentsAsync(ask, ct);
        string[] headers = ["مشتری", "شرح", "زمان", "ثبت‌کننده"];
        object[] Row(ReportRowDto r) => [r.Name, r.Detail, r.Date, r.Person];
        return
        [
            Figures(x.Header,
                [("نوبت انجام‌شده", x.Done), ("نوبت باقی‌مانده", Only(x.Remaining)), ("نوبت لغوشده", x.Canceled), ("ساعت پر سالن‌ها", Hours(x.BusyMinutes)), ("ساعت کاری سالن‌ها", Only(Hours(x.WorkMinutes))), ("مشتری تازه", x.NewCustomers)]),
            new("سالن‌ها", ["سالن", "نوبت", "ساعت پر", "ساعت کاری", "درصد پر بودن"], [.. x.Halls.Select(h => new object[]
                { h.Title, h.Count, Hours(h.BusyMinutes), Hours(h.WorkMinutes), h.WorkMinutes == 0 ? "" : Math.Round(h.BusyMinutes * 100m / h.WorkMinutes) })]),
            Shares("علت لغو", "علت", x.CancelCauses), Shares("روش رزرو", "روش", x.Methods), Shares("نحوهٔ آشنایی", "نحوهٔ آشنایی", x.Discovery),
            await ListAsync("نوبت‌ها", ReportList.Appointments, ask, headers, Row, ct),
            await ListAsync("نوبت‌های باقی‌مانده", ReportList.RemainingAppointments, ask, headers, Row, ct),
            await ListAsync("نوبت‌های لغوشده", ReportList.CanceledAppointments, ask, ["مشتری", "علت و نوع", "زمان", "لغوکننده"], Row, ct),
            await ListAsync("مشتری‌های تازه", ReportList.NewCustomers, ask, ["مشتری", "نحوهٔ آشنایی", "تاریخ ثبت", "ثبت‌کننده"], Row, ct)
        ];
    }

    private async Task<List<ReportSheet>> StaffAsync(ReportAsk ask, CancellationToken ct)
    {
        var x = await reports.StaffAsync(ask, ct);
        return
        [
            new("پرسنل", ["نام", "نقش", "حضور در پروژه", "طراحی عکس", "عکس انتخابی", "طراحی آلبوم", "تدوین فیلم", "نوبت ثبت‌شده", "کار عقب‌افتاده (امروز)", "کار برگشت‌خورده", "از آن‌ها اصلاحیه"],
                [.. x.People.Select(p => new object[]
                    { p.Name, string.Join("، ", p.Roles), p.Times, p.Photos, p.SelectedPhotos, p.Albums, p.Films, p.Appointments, p.Overdue, p.Returns, p.Corrections })]),
            await ListAsync("کارهای عقب‌افتاده", ReportList.Overdue, ask, ["مشتری", "کار", "تاریخ تحویل", "مسئول"], r => [r.Name, r.Detail, r.Date, r.Person], ct),
            await ListAsync("برگشت‌ها", ReportList.Returns, ask, ["مشتری", "شرح", "تاریخ", "مسئول کار", "نوع"], r => [r.Name, r.Detail, r.Date, r.Person, r.Flag ? "اصلاحیه" : "برگشت"], ct)
        ];
    }

    private static (string, ReportFigure)[] Money(ReportMoneyDto x, string money) =>
    [
        ($"فروش بدون مالیات ({money})", x.Sales), ("تعداد فاکتور", Only(x.SalesCount)), ($"مالیات فاکتورها ({money})", Only(x.Tax)), ($"دریافتی ({money})", x.Received),
        ($"عودت ({money})", x.Refunds), ($"هزینه ({money})", x.Expenses), ($"مانده: دریافتی منهای عودت و هزینه ({money})", x.Net)
    ];

    private static ReportFigure Only(decimal value) => new(value, null);
    private static decimal Hours(int minutes) => Math.Round(minutes / 60m, 1);
    private static ReportFigure Hours(ReportFigure x) => new(Hours((int)x.Value), x.Previous == null ? null : Hours((int)x.Previous));

    private static ReportSheet Figures(ReportHeaderDto header, (string Title, ReportFigure Figure)[] rows)
        => new("خلاصه", ["عنوان", $"{header.From} تا {header.To}", header.CompareFrom == null ? "بدون مقایسه" : $"{header.CompareFrom} تا {header.CompareTo}"],
            [.. rows.Select(x => new object[] { x.Title, x.Figure.Value, x.Figure.Previous })]);

    private static ReportSheet Shares(string name, string title, List<ReportShareDto> rows, string money = null)
        => money == null ? new(name, [title, "تعداد"], [.. rows.Select(x => new object[] { x.Label, x.Count })])
            : new(name, [title, "تعداد", $"مبلغ ({money})"], [.. rows.Select(x => new object[] { x.Label, x.Count, x.Value })]);

    private async Task<ReportSheet> ListAsync(string name, ReportList list, ReportAsk ask, string[] headers, Func<ReportRowDto, object[]> row, CancellationToken ct)
    {
        var page = await reports.ListAsync(new ReportListRequest(list, ask.Scope, null, null, 0, ReportRules.MaxExportRows), ct);
        List<object[]> rows = [.. page.Items.Select(row)];
        if (page.Total > page.Items.Count)
            rows.Add([$"فقط {page.Items.Count:N0} ردیف از {page.Total:N0} ردیف در این فایل آمده است. بازهٔ کوتاه‌تری انتخاب کنید."]);
        return new ReportSheet(name, headers, rows);
    }
}
