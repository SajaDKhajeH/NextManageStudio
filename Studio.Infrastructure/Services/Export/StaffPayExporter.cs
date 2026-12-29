using OfficeOpenXml;
using Studio.Application.Features.StaffPay;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Services.Export;

/// <summary>Three sheets: the total of each person, every line behind it, and the work that is not calculated yet.</summary>
public class StaffPayExporter : IStaffPayExporter
{
    public byte[] Export(StaffPayMonthDto month)
    {
        ExcelPackage.License.SetNonCommercialPersonal("Sajad khajeh");
        using var package = new ExcelPackage();
        var money = $"مبلغ ({month.Currency})";

        Sheet(package, "جمع هر نفر", ["نام", "نقش‌ها", "حقوق ثابت", "کارمزد", $"جمع ({month.Currency})", "کار ناقص", "در راه (تخمین)"],
            month.People.Select(x => new object[]
            {
                x.Name, string.Join("، ", x.Roles), x.Salary, x.Commission, x.Total, x.IssueCount, x.Pending.Sum(p => p.Estimate ?? 0)
            }));

        Sheet(package, "ریز حساب", ["نام", "نقش", "پروژه یا نوبت", "روز اجرا", "روز قطعی شدن", "شرح", "تعداد یا مبنا", "نرخ", money],
            month.People.SelectMany(p => p.Salaries.Select(x => new object[] { p.Name, x.RoleTitle, "", "", month.Month, "حقوق ثابت ماه", "", "", x.Amount })
                .Concat(p.Lines.Select(x => new object[]
                {
                    p.Name, x.RoleTitle, x.Title, x.Day, x.EarnedOn, Describe(x), x.Kind is PayLineKind.Unit or PayLineKind.Percent ? x.Quantity : "",
                    string.Join(" + ", x.Segments.Select(s => $"{s.Rate:0.###}{(x.Kind == PayLineKind.Percent ? "٪" : "")}")), x.Amount
                }))));

        Sheet(package, "کارهای ناقص", ["نام", "نقش", "پروژه یا نوبت", "روز اجرا", "مشکل"],
            month.Issues.Select(x => new object[] { x.Person ?? "بدون مسئول", x.RoleTitle, x.Title, x.Day, Describe(x.Code) })
                .Concat(month.NoSalary.Select(x => new object[] { x.Name, x.RoleTitle, "", "", "مبلغ حقوق ثابت وارد نشده" })));
        return package.GetAsByteArray();
    }

    private static string Describe(StaffPayLineDto x) => x.Kind switch
    {
        PayLineKind.Typed => "مبلغ دستی",
        PayLineKind.NoPay => "بدون دستمزد",
        PayLineKind.Clip => "مبلغ نوع کلیپ",
        PayLineKind.Percent => $"درصد از فاکتور {x.InvoiceNumber}",
        _ => x.Unit switch
        {
            StaffPayUnit.SelectedPhoto => "عکس انتخابی",
            StaffPayUnit.Sheet => "برگ آلبوم",
            StaffPayUnit.Minute => "دقیقهٔ فیلم",
            _ => "هر کار"
        }
    };

    private static string Describe(PayIssueCode code) => code switch
    {
        PayIssueCode.NoRule => "نرخ تعیین نشده",
        PayIssueCode.NoPhotoCount => "تعداد عکس انتخابی ثبت نشده",
        PayIssueCode.NoSheetCount => "تعداد برگ ثبت نشده",
        PayIssueCode.NoFilmLength => "طول فیلم نهایی ثبت نشده",
        PayIssueCode.NoPerson => "مسئول کار مشخص نیست",
        PayIssueCode.FailedHalfDone => "پروژه ناموفق شده و کار نیمه‌تمام است",
        _ => "مسئول رزرو در نوبت و تیم پروژه یکی نیست"
    };

    private static void Sheet(ExcelPackage package, string name, string[] headers, IEnumerable<object[]> rows)
    {
        var sheet = package.Workbook.Worksheets.Add(name);
        sheet.View.RightToLeft = true;
        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cells[1, i + 1].Value = headers[i];
            sheet.Column(i + 1).Width = 22;
        }
        sheet.Cells[1, 1, 1, headers.Length].Style.Font.Bold = true;
        // Values only (never formulas), so a name such as "=1+1" stays text.
        var r = 2;
        foreach (var row in rows)
        {
            for (var c = 0; c < row.Length; c++)
            {
                sheet.Cells[r, c + 1].Value = row[c];
                if (row[c] is decimal)
                    sheet.Cells[r, c + 1].Style.Numberformat.Format = "#,##0";
            }
            r++;
        }
    }
}
