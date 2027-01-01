using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Reports;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Shared.Extentions;
using System.Linq.Expressions;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <summary>The lists behind the figures: the same queries as the figures, a page at a time.</summary>
public sealed partial class ReportReader
{
    /// <summary>A row before the names of people are known.</summary>
    private sealed class Row
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public long? FamilyId { get; set; }
        public string Detail { get; set; }
        public List<string> More { get; set; }
        public string Date { get; set; }
        public DateTime? At { get; set; }
        public TimeSpan? Time { get; set; }
        public long? PersonId { get; set; }
        public decimal? Amount { get; set; }
        public long? ProjectId { get; set; }
        public string Code { get; set; }
    }

    public async Task<ReportRowsDto> RowsAsync(ReportListRequest request, string today, CancellationToken ct)
    {
        var (scope, key, search) = (request.Scope, request.Key, string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim());
        long? id = long.TryParse(key, out var number) ? number : null;
        var none = key == None;

        switch (request.List)
        {
            case ReportList.Sales:
            {
                var invoiceNumber = int.TryParse(search.ToEnglishNumber(), out var n) ? n : -1;
                var rows = Invoices(scope).Where(x => (search == null || x.Family.Title.Contains(search) || x.InvoiceNumber == invoiceNumber) && (!none || x.ProjectId == null));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id), x => x.SumPrice - x.SumDiscount, x => new Row
                {
                    Id = x.Id, Name = x.Family.Title, FamilyId = x.FamilyId, Detail = "فاکتور " + x.InvoiceNumber, More = x.Project.ProjectProjectTypes.Select(t => t.ProjectType.Title).ToList(), Date = x.Date,
                    Amount = x.SumPrice - x.SumDiscount, ProjectId = x.ProjectId
                }, ct);
            }
            case ReportList.Receipts:
            {
                var rows = Receipts(scope).Where(x => (search == null || x.Family.Title.Contains(search) || x.TrackingCode.Contains(search))
                    && (id == null || x.PayTypeId == id) && (key != Online || x.OnlinePaymentId != null && x.PayTypeId == null) && (!none || x.PayTypeId == null && x.OnlinePaymentId == null));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id), x => x.BesPrice - x.BedPrice, x => new Row
                {
                    Id = x.Id, Name = x.Family.Title, FamilyId = x.FamilyId, Detail = x.PayType.Title ?? (x.OnlinePaymentId != null ? "آنلاین" : ReportRules.NotSet), Date = x.Date,
                    PersonId = x.OnlinePaymentId != null ? null : x.CreatedById, Amount = x.BesPrice - x.BedPrice, ProjectId = x.ProjectId
                }, ct);
            }
            case ReportList.Refunds:
            {
                var rows = Refunds(scope).Where(x => search == null || x.Family.Title.Contains(search));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id), x => x.BedPrice - x.BesPrice, x => new Row
                {
                    Id = x.Id, Name = x.Family.Title, FamilyId = x.FamilyId, Detail = x.Description, Date = x.Date, PersonId = x.CreatedById, Amount = x.BedPrice - x.BesPrice, ProjectId = x.ProjectId
                }, ct);
            }
            case ReportList.Expenses:
            {
                var rows = Costs(scope).Where(x => (id == null || x.ExpenseTypeId == id)
                    && (search == null || x.ExpenseType.Title.Contains(search) || x.Description.Contains(search) || x.Project.Family.Title.Contains(search)));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id), x => x.Price, x => new Row
                {
                    Id = x.Id, Name = x.ExpenseType.Title ?? "بدون نوع", Detail = x.Description, More = x.Project == null ? new List<string>() : new List<string> { "پروژهٔ " + x.Project.Family.Title },
                    Date = x.Date, PersonId = x.PayFromId, Amount = x.Price, ProjectId = x.ProjectId
                }, ct);
            }
            case ReportList.Debtors:
            {
                var rows = Debtors().Join(db.Set<Family>(), x => x.FamilyId, f => f.Id, (x, f) => new { x.FamilyId, x.Debt, f.Title }).Where(x => search == null || x.Title.Contains(search));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.Debt).ThenBy(x => x.FamilyId), x => x.Debt, x => new Row
                {
                    Id = x.FamilyId, Name = x.Title, FamilyId = x.FamilyId, Date = db.Set<Invoice>().Where(i => i.FamilyId == x.FamilyId).Max(i => i.Date), Amount = x.Debt
                }, ct);
            }
            case ReportList.Cheques:
            {
                var rows = Cheques(scope, key, today).Where(x => search == null || x.Family.Title.Contains(search) || x.CheckNumber.Contains(search));
                return await PageAsync(request, rows, rows.OrderBy(x => x.DueDate).ThenBy(x => x.Id), x => x.Amount, x => new Row
                {
                    Id = x.Id, Name = x.Family.Title, FamilyId = x.FamilyId, Detail = "چک " + x.CheckNumber + "، " + x.BankName, Date = x.DueDate, Amount = x.Amount, ProjectId = x.ProjectId
                }, ct);
            }
            case ReportList.NewProjects:
                return await ProjectsPageAsync(request, NewProjects(scope), search, ct);
            case ReportList.ActiveProjects:
                return await ProjectsPageAsync(request, ActiveProjects(scope.LocationId), search, ct);
            case ReportList.FinishedProjects:
                return await ProjectsPageAsync(request, EndedProjects(scope, false), search, ct);
            case ReportList.FailedProjects:
                return await ProjectsPageAsync(request, EndedProjects(scope, true).Where(x => (id == null || x.FailedReasonId == id) && (!none || x.FailedReasonId == null)), search, ct, true);
            case ReportList.Appointments or ReportList.RemainingAppointments or ReportList.CanceledAppointments:
            {
                var canceled = request.List == ReportList.CanceledAppointments;
                var rows = Appointments(scope).Where(x => x.IsCanceled == canceled && (search == null || x.Family.Title.Contains(search)));
                if (request.List == ReportList.RemainingAppointments)
                    rows = rows.Where(x => x.Date.CompareTo(today) > 0);
                else if (!canceled)
                    rows = rows.Where(x => x.Date.CompareTo(today) <= 0);
                // The key is a hall, "m" + a booking method, or for a canceled one its cause.
                var method = key?.StartsWith('m') == true && long.TryParse(key[1..], out var m) ? m : (long?)null;
                rows = canceled ? rows.Where(x => (id == null || x.CancelCauseId == id) && (!none || x.CancelCauseId == null))
                    : rows.Where(x => (id == null || x.HallId == id) && (!none || x.HallId == null) && (method == null || x.BookingMethodId == method) && (key != "m" + None || x.BookingMethodId == null));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.Date).ThenByDescending(x => x.Time).ThenByDescending(x => x.Id), null, x => new Row
                {
                    Id = x.Id, Name = x.Family.Title, FamilyId = x.FamilyId, Detail = canceled ? x.CancelCause.Title ?? "علت ثبت نشده" : x.Hall.Title ?? "بدون سالن", More = new List<string> { x.PhotoTopic.Title },
                    Date = x.Date, Time = x.Time, PersonId = canceled ? x.CanceledById : x.ReservationPersonnelId ?? x.SchedulerId ?? x.CreatedById, ProjectId = x.ProjectId
                }, ct);
            }
            case ReportList.NewCustomers:
            {
                var rows = NewFamilies(scope).Where(x => (search == null || x.Title.Contains(search)) && (id == null || x.DiscoveryMethodId == id) && (!none || x.DiscoveryMethodId == null));
                return await PageAsync(request, rows, rows.OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Id), null, x => new Row
                {
                    Id = x.Id, Name = x.Title, FamilyId = x.Id, Detail = db.Set<Item>().Where(i => i.Id == x.DiscoveryMethodId).Select(i => i.Title).FirstOrDefault() ?? "نحوهٔ آشنایی ثبت نشده", At = x.CreationTime, PersonId = x.CreatedById
                }, ct);
            }
            default:
                return null;
        }
    }

    private Task<ReportRowsDto> ProjectsPageAsync(ReportListRequest request, IQueryable<Project> projects, string search, CancellationToken ct, bool failed = false)
    {
        var rows = projects.Where(x => search == null || x.Family.Title.Contains(search) || x.Code.Contains(search));
        return PageAsync(request, rows, rows.OrderByDescending(x => x.Id), null, x => new Row
        {
            Id = x.Id, Name = x.Family.Title, FamilyId = x.FamilyId, Code = x.Code, Detail = failed ? x.FailedReason.Title ?? "دلیل ثبت نشده" : x.Status.Title, More = x.ProjectProjectTypes.Select(t => t.ProjectType.Title).ToList(),
            At = x.CreationTime, ProjectId = x.Id
        }, ct);
    }

    private async Task<ReportRowsDto> PageAsync<T>(ReportListRequest request, IQueryable<T> all, IOrderedQueryable<T> ordered, Expression<Func<T, decimal>> amount,
        Expression<Func<T, Row>> select, CancellationToken ct)
    {
        var total = await all.CountAsync(ct);
        var sum = amount == null ? 0 : await all.SumAsync(amount, ct);
        var rows = await ordered.Skip(request.Skip).Take(request.Take).Select(select).ToListAsync(ct);
        var people = await PeopleAsync([.. rows.Where(x => x.PersonId != null).Select(x => x.PersonId.Value).Distinct()], ct);
        return new ReportRowsDto([.. rows.Select(x => new ReportRowDto
        {
            Id = x.Id, Name = x.Name, FamilyId = x.FamilyId, Amount = x.Amount, ProjectId = x.ProjectId, Person = x.PersonId == null ? null : people.GetValueOrDefault(x.PersonId.Value).Name,
            Detail = string.Join("، ", new[] { x.Detail, string.IsNullOrWhiteSpace(x.Code) ? null : $"کد {x.Code}" }.Concat(x.More ?? []).Where(d => !string.IsNullOrWhiteSpace(d))),
            Date = (x.Date ?? x.At?.ToShamsi()) + (x.Time == null ? "" : $" {x.Time.Value:hh\\:mm}")
        })], total, sum);
    }
}
