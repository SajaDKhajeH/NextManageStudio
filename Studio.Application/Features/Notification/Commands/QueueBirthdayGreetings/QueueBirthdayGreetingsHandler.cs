namespace Studio.Application.Features.Notification.Commands.QueueBirthdayGreetings;

using MediatR;
using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

public enum BirthdayTarget { Father, Mother }

public class QueueBirthdayGreetingsHandler
    : IRequestHandler<QueueBirthdayGreetingsCommand, Result<int>>
{
    private readonly IStudioUnitOfWork _uow;

    public QueueBirthdayGreetingsHandler(IStudioUnitOfWork uow) => _uow = uow;

    public async Task<Result<int>> Handle(QueueBirthdayGreetingsCommand request, CancellationToken ct)
    {
        // مجموع ایجاد شده‌ها
        int total = 0;

        var father = await QueueForTarget(request.JobDate, BirthdayTarget.Father, ct);
        if (!father.Success) return father;
        total += father.Data;

        var mother = await QueueForTarget(request.JobDate, BirthdayTarget.Mother, ct);
        if (!mother.Success) return mother;
        total += mother.Data;

        return Result<int>.Ok(total);
    }

    private async Task<Result<int>> QueueForTarget(DateOnly jobDate, BirthdayTarget target, CancellationToken ct)
    {
        // انتخاب Template بر اساس Target
        var templateKey = target switch
        {
            BirthdayTarget.Father => NotificationTemplateKeys.FatherBirthDate,
            BirthdayTarget.Mother => NotificationTemplateKeys.MotherBirthDate,
            _ => throw new NotSupportedException()
        };

        var template = await _uow.NotificationTemplates
            .Where(x => x.Key == templateKey)
            .SingleOrDefaultAsync(ct);

        if (template is null || !template.Active || !template.SendSms)
            return Result<int>.Ok(0);

        // تاریخ هدف میلادی (از JobDate)
        var today = jobDate.ToDateTime(TimeOnly.MinValue);
        //bool isLeapYear = DateTime.IsLeapYear(today.Year);
        int targetMonth = today.Month, targetDay = today.Day;

        var persons = _uow.Persons
            .AsQueryable();

        // فیلتر نقش/جنسیت بر اساس Target (این قسمت را با مدل خودت هماهنگ کن)
        persons = target == BirthdayTarget.Father
            ? persons.Where(p => p.Gender == Gender.Male)      // مثال
            : persons.Where(p => p.Gender == Gender.Female);    // مثال

        // تولد امروز
        var recipientsQuery = persons.Where(p => p.BirthDateMiladi != null);

        // اگر سیاست 29Feb → 28Feb می‌خوای، اینجا اضافه کن
        recipientsQuery = recipientsQuery.Where(p =>
            p.BirthDateMiladi!.Value.Month == targetMonth &&
            p.BirthDateMiladi!.Value.Day == targetDay);

        // Opt-in (اگر داری)
        // recipientsQuery = recipientsQuery.Where(p => p.ReceiveBirthdaySms);

        var recipients = await recipientsQuery
            .Select(p => new
            {
                p.Id,
                p.Mobile,
                FullName = p.FirstName + " " + p.LastName,
            })
            .ToListAsync(ct);

        int created = 0;
        int year = today.Year;

        foreach (var r in recipients)
        {
            if (string.IsNullOrWhiteSpace(r.Mobile))
                continue;

            // ایندم‌پوتنسی: یک‌بار در هر سال، به‌ازای (TenantId, PersonId, Year, TemplateKey, Target)
            bool exists = await _uow.Notifications
                .AnyAsync(x =>
                    x.PersonId == r.Id //&&
                                       //x.Year == year &&                    // پیشنهاد: ستون Year در جدول Notifications
                                       //x.TemplateKey == template.Key &&     // پیشنهاد: ستون TemplateKey
                                       //x.Target == (int)target             // پیشنهاد: ستون Target
                , ct);

            if (exists) continue;

            var dispatch = new Notification
            {
                Id = Guid.NewGuid(),
                PersonId = r.Id,
                Mobile = r.Mobile,
                //TemplateId = template.Id,
                //TemplateKey = template.Key,  // ستون جدید
                //Target = (int)target,        // ستون جدید
                //Year = year,                 // ستون جدید
                //Status = NotificationStatus.Pending,
                SendAt = DateTime.UtcNow     // زمان صف‌شدن؛ زمان ارسال واقعی را Worker ست کند
            };

            _uow.Notifications.Add(dispatch);
            created++;
        }

        var save = await _uow.SaveChangesAsync(ct);
        if (!save.Success)
            return Result<int>.Failed(save.Message);

        return Result<int>.Ok(created);
    }
}