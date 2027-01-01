using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Studio.Domain.Common;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Persistence.StaffEdits;

/// <summary>
/// Reads from the change tracker what the save changes in the things staff work with: invoices, payments, expenses,
/// appointments, projects, customers and follow-ups. Only differences a person can see; a status or a preparation step is left
/// out, because <c>ProductionTransition</c> has it. A cancelled appointment keeps its own record on the row, and a cheque in <c>ChequeHistory</c>.
/// </summary>
internal sealed class StaffEditCollector(StudioDbContext db, HashSet<object> created)
{
    private readonly Dictionary<(StaffEditSubject, long), StaffEditDraft> _edits = [];
    private readonly List<StaffEditDraft> _deletions = [];
    private HashSet<object> _changedSchedules;

    public async Task<List<StaffEditDraft>> CollectAsync(CancellationToken ct)
    {
        var entries = db.ChangeTracker.Entries().ToList();
        // That has found the changes; looking for them again at every read below would be slow on a big project.
        var detect = db.ChangeTracker.AutoDetectChangesEnabled;
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            foreach (var entry in entries.Where(x => x.State == EntityState.Added))
                created.Add(entry.Entity);
            return await ReadAsync(ct);
        }
        finally
        {
            db.ChangeTracker.AutoDetectChangesEnabled = detect;
        }
    }

    private async Task<List<StaffEditDraft>> ReadAsync(CancellationToken ct)
    {
        Invoices();
        Payments();
        Costs();
        Appointments();
        Projects();
        await ProjectTimesAsync(ct);
        await CustomersAsync(ct);
        await FollowupsAsync(ct);

        return [.. _deletions, .. _edits.Values.Where(x => x.Fields.Count > 0)];
    }

    #region Money

    private void Invoices()
    {
        var lines = Entries<InvoiceDetail>().ToLookup(x => x.Entity.Invoice?.Id is > 0 and var id ? id : x.Entity.InvoiceId);
        foreach (var entry in Entries<Invoice>().Where(x => !IsNew(x)))
        {
            var invoice = entry.Entity;
            decimal Final(bool before) => Value<decimal>(entry, nameof(Invoice.SumPrice), before)
                + Value<decimal>(entry, nameof(Invoice.TaxPrice), before) - Value<decimal>(entry, nameof(Invoice.SumDiscount), before);
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Invoice, invoice.Id, $"{invoice.InvoiceNumber}", invoice.FamilyId, invoice.ProjectId,
                    new("تاریخ", ValueKind.Date, Before(entry, nameof(Invoice.Date)), null), new("مبلغ نهایی", ValueKind.Amount, Final(true), null));
                continue;
            }

            var changes = new List<DraftField>();
            Compare(changes, entry, null, nameof(Invoice.FamilyId), "مشتری", ValueKind.Family);
            Compare(changes, entry, null, nameof(Invoice.Date), "تاریخ", ValueKind.Date);
            changes.AddRange(Lines(lines[invoice.Id].ToList()));
            Compare(changes, entry, null, nameof(Invoice.SumDiscount), "تخفیف", ValueKind.Amount);
            Compare(changes, entry, null, nameof(Invoice.TaxPrice), "مالیات", ValueKind.Amount);
            Add(changes, "مبلغ نهایی", ValueKind.Amount, Final(true), Final(false));
            Compare(changes, entry, null, nameof(Invoice.ProjectId), "پروژه", ValueKind.Project);
            Compare(changes, entry, null, nameof(Invoice.Description), "توضیحات", ValueKind.Text);
            Compare(changes, entry, null, nameof(Invoice.IsArchive), "بایگانی", ValueKind.YesNo);
            Edit(StaffEditSubject.Invoice, invoice.Id, changes, x =>
                (x.Title, x.FamilyId, x.ProjectId) = ($"{invoice.InvoiceNumber}", invoice.FamilyId, invoice.ProjectId));
        }
    }

    /// <summary>An edit replaces the lines by new rows, so they are compared per product, not per row.</summary>
    private static IEnumerable<DraftField> Lines(List<EntityEntry<InvoiceDetail>> lines)
    {
        if (!lines.Any(IsWritten))
            yield break;
        foreach (var product in lines.GroupBy(x => x.Entity.ProductId))
        {
            var before = product.Where(x => x.State != EntityState.Added && !Value<bool>(x, nameof(InvoiceDetail.Deleted), true)).ToList();
            var after = product.Where(x => x.State != EntityState.Deleted && !x.Entity.Deleted).ToList();
            var (fromCount, toCount) = (before.Sum(x => Value<int>(x, nameof(InvoiceDetail.Count), true)), after.Sum(x => x.Entity.Count));
            var (fromSum, toSum) = (before.Sum(x => Value<decimal>(x, nameof(InvoiceDetail.SumPrice), true)), after.Sum(x => x.Entity.SumPrice));
            if (fromCount == toCount && fromSum == toSum)
                continue;
            yield return new("قلم", ValueKind.Text, before.Count == 0 ? null : $"{fromCount} عدد", after.Count == 0 ? null : $"{toCount} عدد")
            {
                FromAmount = before.Count == 0 ? null : fromSum, ToAmount = after.Count == 0 ? null : toSum,
                LabelKind = ValueKind.Product, LabelId = product.Key
            };
        }
    }

    private void Payments()
    {
        // The payment of a cheque follows the cheque, whose own history says what happened.
        if (Entries<ChequeHistory>().Any(x => x.State == EntityState.Added))
            return;
        foreach (var entry in Entries<Transaction>().Where(x => IsWritten(x) && !IsNew(x)))
        {
            var payment = entry.Entity;
            if (payment.PayRegard is not (PayRegards.CustomerPay or PayRegards.ScheduleDeposit or PayRegards.CreditRefund))
                continue;
            var refund = payment.PayRegard == PayRegards.CreditRefund;
            var title = refund ? "عودت وجه" : payment.PayRegard == PayRegards.ScheduleDeposit ? "بیعانه" : "دریافت وجه";
            var amount = refund ? nameof(Transaction.BedPrice) : nameof(Transaction.BesPrice);
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Payment, payment.Id, title, payment.FamilyId, payment.ProjectId,
                    new("مبلغ", ValueKind.Amount, Before(entry, amount), null), new("تاریخ", ValueKind.Date, Before(entry, nameof(Transaction.Date)), null),
                    new("نحوه پرداخت", ValueKind.Item, Before(entry, nameof(Transaction.PayTypeId)), null));
                continue;
            }

            var changes = new List<DraftField>();
            Compare(changes, entry, null, amount, "مبلغ", ValueKind.Amount);
            Compare(changes, entry, null, nameof(Transaction.Date), "تاریخ", ValueKind.Date);
            Compare(changes, entry, null, nameof(Transaction.PayTypeId), "نحوه پرداخت", ValueKind.Item);
            Compare(changes, entry, null, nameof(Transaction.CashBankId), "صندوق یا بانک", ValueKind.Item);
            Compare(changes, entry, null, nameof(Transaction.TrackingCode), "کد پیگیری", ValueKind.Text);
            Compare(changes, entry, null, nameof(Transaction.Description), "توضیحات", ValueKind.Text);
            Edit(StaffEditSubject.Payment, payment.Id, changes, x => (x.Title, x.FamilyId, x.ProjectId) = (title, payment.FamilyId, payment.ProjectId));
        }
    }

    private void Costs()
    {
        foreach (var entry in Entries<Cost>().Where(x => IsWritten(x) && !IsNew(x)))
        {
            var cost = entry.Entity;
            var typeId = Value<long>(entry, nameof(Cost.ExpenseTypeId), true);
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Cost, cost.Id, null, null, cost.ProjectId,
                    new("مبلغ", ValueKind.Amount, Before(entry, nameof(Cost.Price)), null), new("تاریخ", ValueKind.Date, Before(entry, nameof(Cost.Date)), null)).TitleItemId = typeId;
                continue;
            }

            var changes = new List<DraftField>();
            Compare(changes, entry, null, nameof(Cost.ExpenseTypeId), "نوع هزینه", ValueKind.Item);
            Compare(changes, entry, null, nameof(Cost.Price), "مبلغ", ValueKind.Amount);
            Compare(changes, entry, null, nameof(Cost.Date), "تاریخ", ValueKind.Date);
            Compare(changes, entry, null, nameof(Cost.PayTypeId), "نحوه پرداخت", ValueKind.Item);
            Compare(changes, entry, null, nameof(Cost.PayFromId), "پرداخت‌کننده", ValueKind.User);
            Compare(changes, entry, null, nameof(Cost.PayToId), "دریافت‌کننده", ValueKind.User);
            Compare(changes, entry, null, nameof(Cost.ProjectId), "پروژه", ValueKind.Project);
            Compare(changes, entry, null, nameof(Cost.TrackingCode), "کد پیگیری", ValueKind.Text);
            Compare(changes, entry, null, nameof(Cost.Description), "توضیحات", ValueKind.Text);
            Edit(StaffEditSubject.Cost, cost.Id, changes, x => (x.TitleItemId, x.ProjectId) = (typeId, cost.ProjectId));
        }
    }

    #endregion

    #region Appointments and projects

    private void Appointments()
    {
        _changedSchedules = new(ReferenceEqualityComparer.Instance);
        foreach (var entry in Entries<Schedule>().Where(IsWritten))
        {
            var schedule = entry.Entity;
            _changedSchedules.Add(schedule);
            if (IsNew(entry))
                continue;
            var title = $"{DateText(Before(entry, nameof(Schedule.Date)))} {ClockText(Before(entry, nameof(Schedule.Time)))}".Trim();
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Appointment, schedule.Id, title, schedule.FamilyId, schedule.ProjectId,
                    new("نوع پروژه", ValueKind.Item, Before(entry, nameof(Schedule.PhotoTopicId)), null), new("سالن", ValueKind.Item, Before(entry, nameof(Schedule.HallId)), null));
                continue;
            }

            var changes = new List<DraftField>();
            if (Value<bool>(entry, nameof(Schedule.IsCanceled), true) && !schedule.IsCanceled)
                changes.Add(new("وضعیت", ValueKind.Text, "لغوشده", "فعال"));
            Compare(changes, entry, null, nameof(Schedule.FamilyId), "مشتری", ValueKind.Family);
            Compare(changes, entry, null, nameof(Schedule.Date), "تاریخ", ValueKind.Date);
            Compare(changes, entry, null, nameof(Schedule.Time), "ساعت", ValueKind.Clock);
            Compare(changes, entry, null, nameof(Schedule.Duration), "مدت", ValueKind.Minutes);
            Compare(changes, entry, null, nameof(Schedule.LocationId), "مکان", ValueKind.Item);
            Compare(changes, entry, null, nameof(Schedule.HallId), "سالن", ValueKind.Item);
            Compare(changes, entry, null, nameof(Schedule.PhotoTopicId), "نوع پروژه", ValueKind.Item);
            Compare(changes, entry, null, nameof(Schedule.BookingMethodId), "روش نوبت‌گیری", ValueKind.Item);
            Compare(changes, entry, null, nameof(Schedule.MinimumPhotoCount), "حداقل تعداد عکس", ValueKind.Number);
            Compare(changes, entry, null, nameof(Schedule.RequiredGetDeposit), "نیاز به بیعانه", ValueKind.YesNo);
            Compare(changes, entry, null, nameof(Schedule.ReservationPersonnelId), "مسئول رزرو", ValueKind.User);
            Compare(changes, entry, null, nameof(Schedule.Description), "توضیحات", ValueKind.Text);
            Edit(StaffEditSubject.Appointment, schedule.Id, changes, x => (x.Title, x.FamilyId, x.ProjectId) = (title, schedule.FamilyId, schedule.ProjectId));
        }
    }

    private void Projects()
    {
        foreach (var entry in Entries<Project>().Where(x => IsWritten(x) && !IsNew(x)))
        {
            var project = entry.Entity;
            var title = Text(Before(entry, nameof(Project.Code))) ?? Text(Before(entry, nameof(Project.Title)));
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Project, project.Id, title, project.FamilyId, project.Id);
                continue;
            }

            var changes = new List<DraftField>();
            Compare(changes, entry, null, nameof(Project.FamilyId), "مشتری", ValueKind.Family);
            Compare(changes, entry, null, nameof(Project.Code), "کد پروژه", ValueKind.Text);
            Compare(changes, entry, null, nameof(Project.Title), "عنوان", ValueKind.Text);
            Compare(changes, entry, null, nameof(Project.IsForce), "فوری", ValueKind.YesNo);
            Compare(changes, entry, null, nameof(Project.HasContract), "قرارداد", ValueKind.YesNo);
            Compare(changes, entry, null, nameof(Project.ContractNumber), "شماره قرارداد", ValueKind.Text);
            Compare(changes, entry, null, nameof(Project.ContractDate), "تاریخ قرارداد", ValueKind.Date);
            Compare(changes, entry, null, nameof(Project.Description), "توضیحات", ValueKind.Text);
            ProjectEdit(project.Id, changes);
        }

        foreach (var type in Entries<ProjectProjectType>().Where(x => x.State is EntityState.Added or EntityState.Deleted && !IsGone(x.Entity.ProjectId)))
            ProjectEdit(type.Entity.ProjectId, [Presence("نوع پروژه", ValueKind.Item, type, type.Entity.ProjectTypeId)]);
    }

    private async Task ProjectTimesAsync(CancellationToken ct)
    {
        foreach (var entry in Entries<ProjectTime>().Where(x => IsWritten(x) && !IsGone(x.Entity.ProjectId)))
        {
            var time = entry.Entity;
            // An appointment that was booked, moved or cancelled takes its time of the project along.
            var follows = _changedSchedules.Any(x => x is Schedule s && (ReferenceEquals(s, time.Schedule) || s.Id > 0 && s.Id == time.ScheduleId));
            var label = TimeLabel(entry);
            if (entry.State == EntityState.Added || IsDeletion(entry))
            {
                if (!follows)
                    ProjectEdit(time.ProjectId, [Presence("تایم", ValueKind.Text, entry, label)]);
                continue;
            }

            var changes = new List<DraftField>();
            if (!follows)
            {
                Compare(changes, entry, label, nameof(ProjectTime.Date), "تاریخ", ValueKind.Date);
                Compare(changes, entry, label, nameof(ProjectTime.Time), "ساعت", ValueKind.Clock);
                Compare(changes, entry, label, nameof(ProjectTime.Duration), "مدت", ValueKind.Minutes);
                Compare(changes, entry, label, nameof(ProjectTime.LocationId), "مکان", ValueKind.Item);
                Compare(changes, entry, label, nameof(ProjectTime.HallId), "سالن", ValueKind.Item);
            }
            Compare(changes, entry, label, nameof(ProjectTime.StaffsActive), "تیم اجرایی", ValueKind.YesNo);
            Compare(changes, entry, label, nameof(ProjectTime.PhotosActive), "عکس", ValueKind.YesNo);
            Compare(changes, entry, label, nameof(ProjectTime.VideosActive), "فیلم", ValueKind.YesNo);
            Compare(changes, entry, label, nameof(ProjectTime.AlbumActive), "آلبوم", ValueKind.YesNo);
            Compare(changes, entry, label, nameof(ProjectTime.EquipmentsActive), "تجهیزات", ValueKind.YesNo);
            ProjectEdit(time.ProjectId, changes);
        }

        var times = await TimesAsync(ct);
        foreach (var rows in Parts<ProjectStaff>(times, x => x.ProjectTimeId, x => x.ProjectTime, x => x.StaffsActive, out var place)
                     .GroupBy(x => (Time: TimeKey(x.Entity.ProjectTimeId, x.Entity.ProjectTime), Person: x.Entity.StaffUserRoleId)))
        {
            // Moving an appointment takes its team off and puts the new shift on: whoever is in both only lost or kept their wage.
            var (off, on) = (rows.FirstOrDefault(IsDeletion), rows.FirstOrDefault(x => x.State == EntityState.Added));
            var (entry, label, changes) = (on ?? off ?? rows.First(), place(rows.First()), new List<DraftField>());
            if (on is null != off is null)
                changes.Add(Presence(Join(label, "تیم اجرایی"), ValueKind.UserRole, entry, rows.Key.Person));
            else if (on is null)
            {
                Compare(changes, entry, label, nameof(ProjectStaff.StaffUserRoleId), "تیم اجرایی", ValueKind.UserRole);
                Compare(changes, entry, label, nameof(ProjectStaff.NoPay), "بدون دستمزد", ValueKind.YesNo, ValueKind.UserRole, rows.Key.Person);
            }
            decimal Fee(EntityEntry<ProjectStaff> row, bool before) => row is null ? 0m
                : row.ComplexProperty(x => x.Fee).Property(x => x.Amount) is var fee && before ? fee.OriginalValue : row.Entity.Fee.Amount;
            Add(changes, Join(label, "دستمزد"), ValueKind.Amount, Fee(off ?? (on is null ? entry : null), true), Fee(on ?? (off is null ? entry : null), false), ValueKind.UserRole, rows.Key.Person);
            ProjectEdit(times[rows.Key.Time].ProjectId, changes);
        }
        foreach (var entry in Parts<ProjectPhoto>(times, x => x.ProjectTimeId, x => x.ProjectTime, x => x.PhotosActive, out var at))
        {
            var changes = new List<DraftField>();
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.DesignerId), "طراح عکس", ValueKind.User);
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.SelectCount), "تعداد عکس انتخابی", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.ThemeCount), "تعداد تم", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.ShotCount), "تعداد شات", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.DeliveryDate), "تحویل عکس", ValueKind.Date);
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.DesignerDescription), "توضیحات عکس", ValueKind.Text);
            Compare(changes, entry, at(entry), nameof(ProjectPhoto.SheetUrl), "فایل عکس‌های انتخابی", ValueKind.Text);
            ProjectEdit(times[TimeKey(entry.Entity.ProjectTimeId, entry.Entity.ProjectTime)].ProjectId, changes);
        }
        foreach (var entry in Parts<ProjectVideo>(times, x => x.ProjectTimeId, x => x.ProjectTime, x => x.VideosActive, out var at))
        {
            var changes = new List<DraftField>();
            Compare(changes, entry, at(entry), nameof(ProjectVideo.Title), "عنوان فیلم", ValueKind.Text);
            Compare(changes, entry, at(entry), nameof(ProjectVideo.EditorId), "تدوین‌گر", ValueKind.User);
            Compare(changes, entry, at(entry), nameof(ProjectVideo.ClipTypeId), "نوع کلیپ", ValueKind.Item);
            Compare(changes, entry, at(entry), nameof(ProjectVideo.VideoDuration), "مدت فیلم", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectVideo.VideoLength), "طول فیلم", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectVideo.DeliveryDate), "تحویل فیلم", ValueKind.Date);
            Compare(changes, entry, at(entry), nameof(ProjectVideo.Description), "توضیحات فیلم", ValueKind.Text);
            ProjectEdit(times[TimeKey(entry.Entity.ProjectTimeId, entry.Entity.ProjectTime)].ProjectId, changes);
        }
        foreach (var entry in Parts<ProjectAlbum>(times, x => x.ProjectTimeId, x => x.ProjectTime, x => x.AlbumActive, out var at))
        {
            var changes = new List<DraftField>();
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.DesignerId), "طراح آلبوم", ValueKind.User);
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.SizeId), "اندازه آلبوم", ValueKind.Item);
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.TypeId), "نوع آلبوم", ValueKind.Item);
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.PageCount), "تعداد صفحه آلبوم", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.ExtraPageCount), "صفحه اضافه آلبوم", ValueKind.Number);
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.DeliveryDate), "تحویل آلبوم", ValueKind.Date);
            Compare(changes, entry, at(entry), nameof(ProjectAlbum.Description), "توضیحات آلبوم", ValueKind.Text);
            ProjectEdit(times[TimeKey(entry.Entity.ProjectTimeId, entry.Entity.ProjectTime)].ProjectId, changes);
        }
        foreach (var entry in Parts<ProjectEquipment>(times, x => x.ProjectTimeId, x => x.ProjectTime, x => x.EquipmentsActive, out var at))
        {
            var changes = new List<DraftField>();
            Compare(changes, entry, at(entry), nameof(ProjectEquipment.EquipmentId), "تجهیزات", ValueKind.Item);
            var cost = entry.ComplexProperty(x => x.Cost).Property(x => x.Amount);
            Add(changes, Join(at(entry), "هزینه"), ValueKind.Amount, entry.State == EntityState.Added ? 0m : cost.OriginalValue,
                IsDeletion(entry) ? 0m : cost.CurrentValue, ValueKind.Item, entry.Entity.EquipmentId);
            Compare(changes, entry, at(entry), nameof(ProjectEquipment.Description), "توضیحات تجهیزات", ValueKind.Text);
            ProjectEdit(times[TimeKey(entry.Entity.ProjectTimeId, entry.Entity.ProjectTime)].ProjectId, changes);
        }
    }

    private sealed record TimeFacts(long ProjectId, string Label, bool Skip, ProjectTime Entity);

    /// <summary>The times whose team, photos, films, album or equipment change. Those that come or go as a whole are one line already.</summary>
    private async Task<Dictionary<long, TimeFacts>> TimesAsync(CancellationToken ct)
    {
        var ids = Written<ProjectStaff>(x => x.ProjectTimeId).Concat(Written<ProjectPhoto>(x => x.ProjectTimeId)).Concat(Written<ProjectVideo>(x => x.ProjectTimeId))
            .Concat(Written<ProjectAlbum>(x => x.ProjectTimeId)).Concat(Written<ProjectEquipment>(x => x.ProjectTimeId)).Where(x => x > 0).Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var tracked = Entries<ProjectTime>().Where(x => ids.Contains(x.Entity.Id)).ToDictionary(x => x.Entity.Id, x =>
            new TimeFacts(x.Entity.ProjectId, TimeLabel(x), x.State == EntityState.Added || IsDeletion(x) || IsGone(x.Entity.ProjectId), x.Entity));
        var missing = ids.Where(x => !tracked.ContainsKey(x)).ToList();
        if (missing.Count > 0)
            foreach (var time in await db.Set<ProjectTime>().AsNoTracking().Where(x => missing.Contains(x.Id)).ToListAsync(ct))
                tracked[time.Id] = new(time.ProjectId, $"{DateText(time.Date)} {ClockText(time.Time)}".Trim(), IsGone(time.ProjectId), time);
        return tracked;
    }

    private IEnumerable<long> Written<T>(Func<T, long> timeId) where T : class => Entries<T>().Where(IsWritten).Select(x => timeId(x.Entity));

    private static long TimeKey(long timeId, ProjectTime time) => timeId > 0 ? timeId : time?.Id ?? 0;

    /// <summary>The changed rows of a part that is in use after the save: switching the part off is one line of its own.</summary>
    private List<EntityEntry<T>> Parts<T>(Dictionary<long, TimeFacts> times, Func<T, long> timeId, Func<T, ProjectTime> time, Func<ProjectTime, bool> active,
        out Func<EntityEntry<T>, string> label) where T : class
    {
        label = x => times[TimeKey(timeId(x.Entity), time(x.Entity))].Label;
        return Entries<T>().Where(x => IsWritten(x) && times.TryGetValue(TimeKey(timeId(x.Entity), time(x.Entity)), out var at) && !at.Skip && active(at.Entity)).ToList();
    }

    private static string TimeLabel(EntityEntry<ProjectTime> entry)
        => $"{DateText(Before(entry, nameof(ProjectTime.Date)) ?? entry.Entity.Date)} {ClockText(Before(entry, nameof(ProjectTime.Time)) ?? entry.Entity.Time)}".Trim();

    /// <summary>A project that is new or deleted in this save, so its parts say nothing more.</summary>
    private bool IsGone(long projectId)
        => projectId <= 0 || Entries<Project>().Any(x => x.Entity.Id == projectId && (IsNew(x) || IsDeletion(x)));

    private void ProjectEdit(long projectId, List<DraftField> changes) => Edit(StaffEditSubject.Project, projectId, changes, x => x.ProjectId = projectId);

    #endregion

    #region Customers and follow-ups

    private async Task CustomersAsync(CancellationToken ct)
    {
        foreach (var entry in Entries<Family>().Where(x => IsWritten(x) && !IsNew(x)))
        {
            var family = entry.Entity;
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Customer, family.Id, null, family.Id, null);
                continue;
            }

            var changes = new List<DraftField>();
            Compare(changes, entry, null, nameof(Family.Title), "عنوان", ValueKind.Text);
            Parent(changes, entry, "پدر", nameof(Family.FatherId), family.Father);
            Parent(changes, entry, "مادر", nameof(Family.MotherId), family.Mother);
            Compare(changes, entry, null, nameof(Family.Tel), "تلفن", ValueKind.Text);
            Compare(changes, entry, null, nameof(Family.Address), "نشانی", ValueKind.Text);
            Compare(changes, entry, null, nameof(Family.MarriageDate), "تاریخ ازدواج", ValueKind.Date);
            Compare(changes, entry, null, nameof(Family.DiscoveryMethodId), "روش آشنایی", ValueKind.Item);
            Compare(changes, entry, null, nameof(Family.Active), "فعال", ValueKind.YesNo);
            Compare(changes, entry, null, nameof(Family.RequireSettlementForMediaApproval), "نمایش عکس بعد از تسویه", ValueKind.YesNo);
            Compare(changes, entry, null, nameof(Family.Description), "توضیحات", ValueKind.Text);
            CustomerEdit(family.Id, changes);
        }

        // Parents are people of their own; staff are people too, but never a parent's row.
        var people = Entries<Person>().Where(x => x.Entity is not User && x.State == EntityState.Modified && !IsNew(x)).ToList();
        if (people.Count > 0)
        {
            var ids = people.Select(x => x.Entity.Id).ToList();
            var families = await db.Set<Family>().AsNoTracking()
                .Where(x => ids.Contains(x.FatherId.Value) || ids.Contains(x.MotherId.Value)).Select(x => new { x.Id, x.FatherId, x.MotherId }).ToListAsync(ct);
            foreach (var entry in people)
                if (families.FirstOrDefault(x => x.FatherId == entry.Entity.Id || x.MotherId == entry.Entity.Id) is { } family && !IsFamilyGone(family.Id))
                    CustomerEdit(family.Id, PersonChanges(entry, family.FatherId == entry.Entity.Id ? "پدر" : "مادر"));
        }

        foreach (var entry in Entries<Child>().Where(x => IsWritten(x) && !IsFamilyGone(x.Entity.FamilyId)))
        {
            var name = $"{Before(entry, nameof(Child.FirstName)) ?? entry.Entity.FirstName} {Before(entry, nameof(Child.LastName)) ?? entry.Entity.LastName}".Trim();
            if (entry.State == EntityState.Added || IsDeletion(entry))
            {
                CustomerEdit(entry.Entity.FamilyId, [Presence("فرزند", ValueKind.Text, entry, name)]);
                continue;
            }
            var changes = new List<DraftField>();
            var label = $"فرزند {name}";
            Compare(changes, entry, label, nameof(Child.FirstName), "نام", ValueKind.Text);
            Compare(changes, entry, label, nameof(Child.LastName), "نام خانوادگی", ValueKind.Text);
            Compare(changes, entry, label, nameof(Child.BirthDate), "تاریخ تولد", ValueKind.Date);
            Compare(changes, entry, label, nameof(Child.HospitalId), "بیمارستان", ValueKind.Item);
            CustomerEdit(entry.Entity.FamilyId, changes);
        }
    }

    private static List<DraftField> PersonChanges(EntityEntry<Person> entry, string who)
    {
        var changes = new List<DraftField>();
        Compare(changes, entry, who, nameof(Person.FirstName), "نام", ValueKind.Text);
        Compare(changes, entry, who, nameof(Person.LastName), "نام خانوادگی", ValueKind.Text);
        Compare(changes, entry, who, nameof(Person.Mobile), "موبایل", ValueKind.Text);
        Compare(changes, entry, who, nameof(Person.BirthDate), "تاریخ تولد", ValueKind.Date);
        return changes;
    }

    /// <summary>A parent who is added to the customer or taken off it.</summary>
    private void Parent(List<DraftField> changes, EntityEntry<Family> family, string who, string property, Person parent)
    {
        if (parent != null && db.Entry(parent).State == EntityState.Added)
            changes.Add(new(who, ValueKind.Text, null, $"{parent} {parent.Mobile}".Trim()));
        else if (Value<long?>(family, property, true) is > 0 && Value<long?>(family, property, false) is not > 0)
            changes.Add(new(who, ValueKind.Text, Entries<Person>().Find(x => x.Entity.Id == Value<long?>(family, property, true))?.Entity.ToString() ?? "ثبت شده", null));
    }

    private bool IsFamilyGone(long familyId)
        => familyId <= 0 || Entries<Family>().Any(x => x.Entity.Id == familyId && (IsNew(x) || IsDeletion(x)));

    private void CustomerEdit(long familyId, List<DraftField> changes) => Edit(StaffEditSubject.Customer, familyId, changes, x => x.FamilyId = familyId);

    private async Task FollowupsAsync(CancellationToken ct)
    {
        foreach (var entry in Entries<Track>().Where(x => IsWritten(x) && !IsNew(x)))
        {
            var track = entry.Entity;
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Followup, track.Id, null, track.FamilyId, null).TitleItemId = track.TypeId;
                continue;
            }
            var changes = new List<DraftField>();
            Compare(changes, entry, null, nameof(Track.TypeId), "نوع پیگیری", ValueKind.Item);
            if (Value<bool>(entry, nameof(Track.IsCaseClosed), true) && !track.IsCaseClosed)
                changes.Add(new("وضعیت", ValueKind.Text, "بسته", "باز"));
            Edit(StaffEditSubject.Followup, track.Id, changes, x => (x.TitleItemId, x.FamilyId) = (track.TypeId, track.FamilyId));
        }

        var details = Entries<TrackDetail>().Where(x => IsWritten(x) && !IsNew(x)
            && !Entries<Track>().Any(t => t.Entity.Id == x.Entity.TrackId && IsDeletion(t))).ToList();
        if (details.Count == 0)
            return;
        var ids = details.Select(x => x.Entity.TrackId).Distinct().ToList();
        var tracks = await db.Set<Track>().AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.FamilyId, x.TypeId }).ToDictionaryAsync(x => x.Id, ct);
        foreach (var entry in details)
        {
            tracks.TryGetValue(entry.Entity.TrackId, out var track);
            if (IsDeletion(entry))
            {
                Deletion(StaffEditSubject.Followup, entry.Entity.TrackId, null, track?.FamilyId, null,
                    new("تاریخ", ValueKind.Date, Before(entry, nameof(TrackDetail.Date)), null), new("شرح", ValueKind.Text, Before(entry, nameof(TrackDetail.Desc)), null)).TitleItemId = track?.TypeId;
                continue;
            }
            var changes = new List<DraftField>();
            Compare(changes, entry, null, nameof(TrackDetail.Desc), "شرح", ValueKind.Text);
            Compare(changes, entry, null, nameof(TrackDetail.Date), "تاریخ", ValueKind.Date);
            Compare(changes, entry, null, nameof(TrackDetail.Time), "ساعت", ValueKind.Text);
            Compare(changes, entry, null, nameof(TrackDetail.NextDate), "پیگیری بعدی", ValueKind.Date);
            Compare(changes, entry, null, nameof(TrackDetail.NextTime), "ساعت پیگیری بعدی", ValueKind.Text);
            Compare(changes, entry, null, nameof(TrackDetail.NextTrackById), "مسئول پیگیری بعدی", ValueKind.User);
            Edit(StaffEditSubject.Followup, entry.Entity.TrackId, changes, x => (x.TitleItemId, x.FamilyId) = (track?.TypeId, track?.FamilyId));
        }
    }

    #endregion

    #region Reading the tracker

    private List<EntityEntry<T>> Entries<T>() where T : class => db.ChangeTracker.Entries<T>().ToList();

    private bool IsNew(EntityEntry entry) => entry.State == EntityState.Added || created.Contains(entry.Entity);

    private static bool IsWritten(EntityEntry entry) => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted;

    private static bool IsDeletion(EntityEntry entry)
        => entry.State == EntityState.Deleted
           || entry.State == EntityState.Modified && entry.Entity is BaseEntity { Deleted: true } && !Value<bool>(entry, nameof(BaseEntity.Deleted), true);

    private static object Before(EntityEntry entry, string property)
        => entry.State == EntityState.Added ? null : entry.Property(property).OriginalValue;

    private static T Value<T>(EntityEntry entry, string property, bool before)
        => (before ? entry.Property(property).OriginalValue : entry.Property(property).CurrentValue) is T value ? value : default;

    private StaffEditDraft Deletion(StaffEditSubject subject, long id, string title, long? familyId, long? projectId, params DraftField[] fields)
    {
        var draft = new StaffEditDraft(subject, StaffEditKind.Delete, id) { Title = title, FamilyId = familyId, ProjectId = projectId };
        draft.Fields.AddRange(fields.Where(x => !IsEmpty(x.From)));
        _deletions.Add(draft);
        return draft;
    }

    /// <summary>All changes of one thing in one save are one edit.</summary>
    private void Edit(StaffEditSubject subject, long id, List<DraftField> changes, Action<StaffEditDraft> describe)
    {
        if (changes.Count == 0)
            return;
        if (!_edits.TryGetValue((subject, id), out var draft))
            _edits[(subject, id)] = draft = new(subject, StaffEditKind.Edit, id);
        describe(draft);
        draft.Fields.AddRange(changes);
    }

    private static DraftField Presence(string label, ValueKind kind, EntityEntry entry, object value)
        => entry.State == EntityState.Added ? new(label, kind, null, value) : new(label, kind, value, null);

    private static void Compare(List<DraftField> changes, EntityEntry entry, string place, string property, string label, ValueKind kind,
        ValueKind labelKind = default, long labelId = 0)
    {
        var from = entry.State == EntityState.Added ? null : entry.Property(property).OriginalValue;
        var to = IsDeletion(entry) ? null : entry.Property(property).CurrentValue;
        Add(changes, Join(place, label), kind, from, to, labelKind, labelId);
    }

    private static void Add(List<DraftField> changes, string label, ValueKind kind, object from, object to, ValueKind labelKind = default, long labelId = 0)
    {
        if (!Same(kind, from, to))
            changes.Add(new(label, kind, from, to) { LabelKind = labelKind, LabelId = labelId });
    }

    private static string Join(string place, string label) => string.IsNullOrEmpty(place) ? label : $"{label} ({place})";

    internal static bool IsEmpty(object value) => value switch
    {
        null => true,
        string text => string.IsNullOrWhiteSpace(text),
        long id => id == 0,
        int number => number == 0,
        decimal amount => amount == 0,
        bool flag => !flag,
        _ => false
    };

    /// <summary>Nothing, zero, «no» and blank text are the same thing to a reader.</summary>
    internal static bool Same(ValueKind kind, object from, object to)
    {
        if (IsEmpty(from) || IsEmpty(to))
            return IsEmpty(from) && IsEmpty(to);
        return kind switch
        {
            ValueKind.Date => DateText(from) == DateText(to),
            ValueKind.Text => Text(from) == Text(to),
            _ => Equals(from, to)
        };
    }

    internal static string Text(object value) => string.IsNullOrWhiteSpace(value as string) ? null : ((string)value).Replace("\r\n", "\n").Trim();

    /// <summary>Old rows have dates without leading zeros.</summary>
    internal static string DateText(object value)
        => Text(value) is not { } text ? null
            : string.Join('/', text.ToEnglishNumber().Split('/').Select(x => x.Trim().PadLeft(2, '0')));

    internal static string ClockText(object value) => value is TimeSpan time ? time.ToString(@"hh\:mm") : null;

    #endregion
}
