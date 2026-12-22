using OfficeOpenXml;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;

namespace Studio.Infrastructure.Services.Export;

public class ExecutionPerformanceExporter : IExecutionPerformanceExporter
{
    public byte[] Export(IReadOnlyList<PerformanceRow> rows)
    {
        ExcelPackage.License.SetNonCommercialPersonal("Sajad khajeh");
        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add("عملکرد پرسنل");
        sheet.View.RightToLeft = true;

        string[] headers = ["پرسنل", "نقش", "پروژه", "تایم", "زمان انجام", "ثبت‌کننده", "وضعیت"];
        for (var i = 0; i < headers.Length; i++)
            sheet.Cells[1, i + 1].Value = headers[i];
        sheet.Cells[1, 1, 1, headers.Length].Style.Font.Bold = true;

        // Values only (never formulas), so a title such as "=1+1" stays text.
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            string[] values = [row.PersonnelTitle, row.RoleTitle, row.ProjectTitle, row.TimeTitle, row.CompletedAtShamsi, row.ActorTitle, row.StateTitle];
            for (var c = 0; c < values.Length; c++)
                sheet.Cells[i + 2, c + 1].Value = values[c];
        }
        for (var c = 1; c <= headers.Length; c++)
            sheet.Column(c).Width = 24;
        return package.GetAsByteArray();
    }
}
