using OfficeOpenXml;
using Studio.Application.Features.Reports;

namespace Studio.Infrastructure.Services.Export;

public class ReportExporter : IReportExporter
{
    public byte[] Export(IReadOnlyList<ReportSheet> sheets)
    {
        ExcelPackage.License.SetNonCommercialPersonal("Sajad khajeh");
        using var package = new ExcelPackage();
        foreach (var sheet in sheets)
            package.AddTable(sheet.Name, sheet.Headers, sheet.Rows);
        return package.GetAsByteArray();
    }
}
