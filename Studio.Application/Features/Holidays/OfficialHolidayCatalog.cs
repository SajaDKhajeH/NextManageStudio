namespace Studio.Application.Features.Holidays;

/// <param name="Date">Jalali date, <c>yyyy/MM/dd</c> in Latin digits.</param>
public record OfficialHoliday(string Date, string Title);

/// <summary>
/// Iran's official public holidays, one list for every studio. Display only: it closes no day and blocks no booking
/// (that is <c>StudioWorkDay.IsOff</c> and the studio's own <c>Holiday</c> rows).
/// Only years whose official calendar (Calendar Center, University of Tehran) is published are listed, because the lunar
/// occasions move every year. Each autumn add the next year's method to <see cref="All"/>; a lunar date can still shift by one day.
/// </summary>
public static class OfficialHolidayCatalog
{
    public static readonly IReadOnlyList<OfficialHoliday> All = [.. Year1405(), .. Year1406()];

    private static IEnumerable<OfficialHoliday> Year1405() =>
    [
        new("1405/01/01", "عید نوروز"),
        new("1405/01/02", "عید نوروز"),
        new("1405/01/03", "عید نوروز"),
        new("1405/01/04", "عید نوروز"),
        new("1405/01/12", "روز جمهوری اسلامی"),
        new("1405/01/13", "روز طبیعت"),
        new("1405/01/24", "شهادت امام جعفر صادق (ع)"),
        new("1405/03/06", "عید قربان"),
        new("1405/03/14", "رحلت امام خمینی و عید غدیر خم"),
        new("1405/03/15", "قیام ۱۵ خرداد"),
        new("1405/04/03", "تاسوعای حسینی"),
        new("1405/04/04", "عاشورای حسینی"),
        new("1405/05/13", "اربعین حسینی"),
        new("1405/05/21", "رحلت پیامبر (ص) و شهادت امام حسن (ع)"),
        new("1405/05/22", "شهادت امام رضا (ع)"),
        new("1405/05/30", "شهادت امام حسن عسکری (ع)"),
        new("1405/06/08", "ولادت پیامبر (ص) و امام صادق (ع)"),
        new("1405/08/22", "شهادت حضرت فاطمه (س)"),
        new("1405/10/02", "ولادت امام علی (ع)"),
        new("1405/10/16", "مبعث پیامبر (ص)"),
        new("1405/11/04", "ولادت امام زمان (عج)"),
        new("1405/11/22", "پیروزی انقلاب اسلامی"),
        new("1405/12/09", "شهادت امام علی (ع)"),
        new("1405/12/19", "عید فطر"),
        new("1405/12/20", "تعطیلی عید فطر"),
        new("1405/12/29", "ملی شدن صنعت نفت"),
    ];

    private static IEnumerable<OfficialHoliday> Year1406() =>
    [
        new("1406/01/01", "عید نوروز"),
        new("1406/01/02", "عید نوروز"),
        new("1406/01/03", "عید نوروز"),
        new("1406/01/04", "عید نوروز"),
        new("1406/01/12", "روز جمهوری اسلامی"),
        new("1406/01/13", "روز طبیعت"),
        new("1406/01/14", "شهادت امام جعفر صادق (ع)"),
        new("1406/02/27", "عید قربان"),
        new("1406/03/04", "عید غدیر خم"),
        new("1406/03/14", "رحلت امام خمینی"),
        new("1406/03/15", "قیام ۱۵ خرداد"),
        new("1406/03/24", "تاسوعای حسینی"),
        new("1406/03/25", "عاشورای حسینی"),
        new("1406/05/03", "اربعین حسینی"),
        new("1406/05/11", "رحلت پیامبر (ص) و شهادت امام حسن (ع)"),
        new("1406/05/12", "شهادت امام رضا (ع)"),
        new("1406/05/20", "شهادت امام حسن عسکری (ع)"),
        new("1406/05/29", "ولادت پیامبر (ص) و امام صادق (ع)"),
        new("1406/08/12", "شهادت حضرت فاطمه (س)"),
        new("1406/09/21", "ولادت امام علی (ع)"),
        new("1406/10/05", "مبعث پیامبر (ص)"),
        new("1406/10/23", "ولادت امام زمان (عج)"),
        new("1406/11/22", "پیروزی انقلاب اسلامی"),
        new("1406/11/28", "شهادت امام علی (ع)"),
        new("1406/12/08", "عید فطر"),
        new("1406/12/09", "تعطیلی عید فطر"),
        new("1406/12/29", "ملی شدن صنعت نفت"),
    ];
}
