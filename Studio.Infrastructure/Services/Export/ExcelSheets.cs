using OfficeOpenXml;

namespace Studio.Infrastructure.Services.Export;

/// <summary>The plain right-to-left sheet the exports share.</summary>
internal static class ExcelSheets
{
    public static void AddTable(this ExcelPackage package, string name, IReadOnlyList<string> headers, IEnumerable<object[]> rows)
    {
        var sheet = package.Workbook.Worksheets.Add(name);
        sheet.View.RightToLeft = true;
        for (var i = 0; i < headers.Count; i++)
        {
            sheet.Cells[1, i + 1].Value = headers[i];
            sheet.Column(i + 1).Width = 22;
        }
        sheet.Cells[1, 1, 1, headers.Count].Style.Font.Bold = true;
        // Values only (never formulas), so a name such as "=1+1" stays text.
        var r = 2;
        foreach (var row in rows)
        {
            for (var c = 0; c < row.Length; c++)
            {
                sheet.Cells[r, c + 1].Value = row[c];
                if (row[c] is decimal number)
                    sheet.Cells[r, c + 1].Style.Numberformat.Format = number == decimal.Truncate(number) ? "#,##0" : "#,##0.##";
            }
            r++;
        }
    }
}
