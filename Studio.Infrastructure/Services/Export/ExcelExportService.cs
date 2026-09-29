using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Services.Export;

public class ExcelExportService : IExportService
{
    private readonly IStudioUnitOfWork _uow;
    public ExcelExportService(IStudioUnitOfWork uow)
    {
        ExcelPackage.License.SetNonCommercialPersonal("Sajad khajeh");
        _uow = uow;
    }

    public async Task<byte[]> ExportTenantDataAsync(int tenantId, CancellationToken ct)
    {
        using var package = new ExcelPackage();

        await AddFamilySheetAsync(package, tenantId, ct);
        await AddProjectsSheetAsync(package, tenantId, ct);
        await AddSchedulesSheetAsync(package, tenantId, ct);
        await AddInvoicesSheetAsync(package, tenantId, ct);
        await AddTransactionsSheetAsync(package, tenantId, ct);
        await AddCostsSheetAsync(package, tenantId, ct);

        return package.GetAsByteArray();
    }

    private async Task AddFamilySheetAsync(ExcelPackage package, int tenantId, CancellationToken ct)
    {
        var ws = package.Workbook.Worksheets.Add("خانواده ها");

        // Header
        ws.Cells[1, 1].Value = "شناسه";
        ws.Cells[1, 2].Value = "عنوان";
        ws.Cells[1, 3].Value = "زمان ایجاد";
        ws.Cells[1, 4].Value = "تلفن";
        ws.Cells[1, 5].Value = "آدرس";
        ws.Cells[1, 6].Value = "تاریخ ازدواج";

        ws.Cells[1, 7].Value = "نام خانم";
        ws.Cells[1, 8].Value = "نام خانوادگی خانم";
        ws.Cells[1, 9].Value = "موبایل خانم";
        ws.Cells[1, 10].Value = "تاریخ تولد خانم";

        ws.Cells[1, 11].Value = "نام آقا";
        ws.Cells[1, 12].Value = "نام خانوادگی آقا";
        ws.Cells[1, 13].Value = "موبایل آقا";
        ws.Cells[1, 14].Value = "تاریخ تولد آقا";

        ws.Cells[1, 15].Value = "نام فرزند";
        ws.Cells[1, 16].Value = "تاریخ تولد فرزند";

        var families = await _uow.Families
            .IgnoreQueryFilters()
            .Include(x => x.Father)
            .Include(x => x.Mother)
            .Include(x => x.Children)
            .Where(x => x.TenantId == tenantId)
            .Where(x => !x.Deleted)
            .ToListAsync(ct);

        int row = 2;
        foreach (var f in families)
        {
            int startRow = row;

            // اگر خانواده فرزند داشت، برای هر فرزند یک ردیف بساز
            if (f.Children.Any())
            {
                foreach (var child in f.Children)
                {
                    ws.Cells[row, 1].Value = f.Id;
                    ws.Cells[row, 2].Value = f.Title;
                    ws.Cells[row, 3].Value = f.CreationTime.ToShamsiWithTime();
                    ws.Cells[row, 4].Value = f.Tel;
                    ws.Cells[row, 5].Value = f.Address;
                    ws.Cells[row, 6].Value = f.MarriageDate;

                    if (f.Mother != null && !f.Mother.Deleted)
                    {
                        ws.Cells[row, 7].Value = f.Mother.FirstName;
                        ws.Cells[row, 8].Value = f.Mother.LastName;
                        ws.Cells[row, 9].Value = f.Mother.Mobile;
                        ws.Cells[row, 10].Value = f.Mother.BirthDate;
                    }

                    if (f.Father != null && !f.Father.Deleted)
                    {
                        ws.Cells[row, 11].Value = f.Father.FirstName;
                        ws.Cells[row, 12].Value = f.Father.LastName;
                        ws.Cells[row, 13].Value = f.Father.Mobile;
                        ws.Cells[row, 14].Value = f.Father.BirthDate;
                    }

                    ws.Cells[row, 15].Value = child.FirstName;
                    ws.Cells[row, 16].Value = child.BirthDate;

                    row++;
                }

                // Merge ستون‌های خانواده برای readability
                ws.Cells[startRow, 1, row - 1, 1].Merge = true;
                ws.Cells[startRow, 2, row - 1, 2].Merge = true;
                ws.Cells[startRow, 3, row - 1, 3].Merge = true;
                ws.Cells[startRow, 4, row - 1, 4].Merge = true;
                ws.Cells[startRow, 5, row - 1, 5].Merge = true;
                ws.Cells[startRow, 6, row - 1, 6].Merge = true;
                ws.Cells[startRow, 7, row - 1, 10].Merge = true; // ستون‌های مادر
                ws.Cells[startRow, 11, row - 1, 14].Merge = true; // ستون‌های پدر
            }
            else
            {
                // اگر فرزندی نبود، فقط یک ردیف بساز
                ws.Cells[row, 1].Value = f.Id;
                ws.Cells[row, 2].Value = f.Title;
                ws.Cells[row, 3].Value = f.CreationTime.ToShamsiWithTime();
                ws.Cells[row, 4].Value = f.Tel;
                ws.Cells[row, 5].Value = f.Address;
                ws.Cells[row, 6].Value = f.MarriageDate;

                if (f.Mother != null && !f.Mother.Deleted)
                {
                    ws.Cells[row, 7].Value = f.Mother.FirstName;
                    ws.Cells[row, 8].Value = f.Mother.LastName;
                    ws.Cells[row, 9].Value = f.Mother.Mobile;
                    ws.Cells[row, 10].Value = f.Mother.BirthDate;
                }

                if (f.Father != null && !f.Father.Deleted)
                {
                    ws.Cells[row, 11].Value = f.Father.FirstName;
                    ws.Cells[row, 12].Value = f.Father.LastName;
                    ws.Cells[row, 13].Value = f.Father.Mobile;
                    ws.Cells[row, 14].Value = f.Father.BirthDate;
                }

                row++;
            }
        }
    }
    private async Task AddProjectsSheetAsync(ExcelPackage package, int tenantId, CancellationToken ct)
    {
        var ws = package.Workbook.Worksheets.Add("پروژه ها");

        // Header
        ws.Cells[1, 1].Value = "شناسه پروژه";
        ws.Cells[1, 2].Value = "عنوان";
        ws.Cells[1, 3].Value = "نوع پروژه";
        ws.Cells[1, 4].Value = "تاریخ شروع";
        ws.Cells[1, 5].Value = "تاریخ پایان";
        ws.Cells[1, 6].Value = "خانواده";
        ws.Cells[1, 7].Value = "طراح";
        ws.Cells[1, 8].Value = "ادیتور";
        ws.Cells[1, 9].Value = "وضعیت";

        ws.Cells[1, 10].Value = "نوع فایل";
        ws.Cells[1, 11].Value = "عنوان فایل";
        ws.Cells[1, 12].Value = "توضیحات فایل";

        ws.Cells[1, 13].Value = "ذی‌نفع";
        ws.Cells[1, 14].Value = "مبلغ";
        ws.Cells[1, 15].Value = "توضیحات";

        var projects = await _uow.Projects
            .IgnoreQueryFilters()
            //.Include(x => x.ProjectType)//TODO:
            .Include(x => x.Family)
            //.Include(x => x.Designer)//TODO:
            //.Include(x => x.Editor)//TODO:
            .Include(x => x.Status)
            //.Include(x => x.ProjectFiles)//TODO:
            //.Include(x => x.ProjectExpenses)//TODO:
            .Include(x => x.ProjectTimes)
            .Where(x => x.TenantId == tenantId)
            .Where(x => !x.Deleted)
            .ToListAsync(ct);

        int row = 2;

        foreach (var p in projects)
        {
            var files = p.ProjectTimes.SelectMany(x => x.Photos).ToList();
            var beneficiaries = p.ProjectTimes.SelectMany(x => x.Staffs)
                .ToList();

            int maxRows = Math.Max(files.Count, beneficiaries.Count);
            maxRows = Math.Max(maxRows, 1);

            int startRow = row;

            for (int i = 0; i < maxRows; i++)
            {
                //TODO:
                var file = i < files.Count ? files[i] : null;
                var ben = i < beneficiaries.Count ? beneficiaries[i] : null;

                //ws.Cells[row, 10].Value = file?.ProjectFileType.ToString();
                //ws.Cells[row, 11].Value = file?.Title;
                //ws.Cells[row, 12].Value = file?.Description;

                //ws.Cells[row, 13].Value = ben?.Title;
                //ws.Cells[row, 14].Value = ben?.Price;
                //ws.Cells[row, 15].Value = ben?.Description;

                row++;
            }

            // Fill project main info (merged)
            ws.Cells[startRow, 1].Value = p.Id;
            ws.Cells[startRow, 2].Value = p.Title;
            //ws.Cells[startRow, 3].Value = p.ProjectType?.Title;//TODO:
            ws.Cells[startRow, 4].Value = string.Join("-", p.ProjectTimes.Select(x => x.Date));//TODO: ?
            ws.Cells[startRow, 5].Value = "-";//TODO: ?
            ws.Cells[startRow, 6].Value = p.Family?.Title;
            //TODO: ?
            //if (p.Designer != null)
            //{
            //    ws.Cells[startRow, 7].Value = $"{p.Designer.FirstName} {p.Designer.LastName}";
            //}
            //if (p.Editor != null)
            //{
            //    ws.Cells[startRow, 8].Value = $"{p.Editor.FirstName} {p.Editor.LastName}";
            //}
            ws.Cells[startRow, 9].Value = p.Status?.Title;

            // Merge project info columns
            for (int col = 1; col <= 9; col++)
            {
                ws.Cells[startRow, col, row - 1, col].Merge = true;
                ws.Cells[startRow, col, row - 1, col].Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            }
        }
    }
    private async Task AddSchedulesSheetAsync(ExcelPackage package, int tenantId, CancellationToken ct)
    {
        var ws = package.Workbook.Worksheets.Add("نوبت ها");

        // Header
        ws.Cells[1, 1].Value = "شناسه نوبت";
        ws.Cells[1, 2].Value = "خانواده";
        ws.Cells[1, 3].Value = "پروژه";
        ws.Cells[1, 4].Value = "تاریخ شمسی";
        ws.Cells[1, 5].Value = "ساعت";
        ws.Cells[1, 6].Value = "مدت (دقیقه)";
        ws.Cells[1, 7].Value = "هزینه";
        ws.Cells[1, 8].Value = "لوکیشن";
        ws.Cells[1, 9].Value = "موضوع عکس";
        ws.Cells[1, 10].Value = "توضیحات";

        ws.Cells[1, 11].Value = "لغو شده؟";
        ws.Cells[1, 12].Value = "زمان لغو";
        ws.Cells[1, 13].Value = "علت لغو";
        ws.Cells[1, 14].Value = "توضیح لغو";

        var schedules = await _uow.Schedules
            .IgnoreQueryFilters()
            .Include(x => x.Family)
            .Include(x => x.Project)
            .Include(x => x.Location)
            .Include(x => x.PhotoTopic)
            .Include(x => x.CancelCause)
            .Where(x => x.TenantId == tenantId)
            .Where(x => !x.Deleted)
            .ToListAsync(ct);

        int row = 2;

        foreach (var s in schedules)
        {
            ws.Cells[row, 1].Value = s.Id;
            ws.Cells[row, 2].Value = s.Family?.Title;
            ws.Cells[row, 3].Value = s.Project?.Title;
            ws.Cells[row, 4].Value = s.Date;
            ws.Cells[row, 5].Value = s.Time?.ToTime();
            ws.Cells[row, 6].Value = s.Duration;
            ws.Cells[row, 7].Value = s.Cost;
            ws.Cells[row, 8].Value = s.Location?.Title;
            ws.Cells[row, 9].Value = s.PhotoTopic?.Title;
            ws.Cells[row, 10].Value = s.Description;

            if (s.IsCanceled)
            {
                ws.Cells[row, 11].Value = "بله";
                ws.Cells[row, 12].Value = s.CancelTime?.ToShamsiWithTime();
                ws.Cells[row, 13].Value = s.CancelCause?.Title;
                ws.Cells[row, 14].Value = s.CancelDesc;
            }
            else
            {
                ws.Cells[row, 11].Value = "خیر";
            }


            row++;
        }
    }
    private async Task AddInvoicesSheetAsync(ExcelPackage package, int tenantId, CancellationToken ct)
    {
        var ws = package.Workbook.Worksheets.Add("فاکتورها");

        // Header
        ws.Cells[1, 1].Value = "شناسه فاکتور";
        ws.Cells[1, 2].Value = "شماره فاکتور";
        ws.Cells[1, 3].Value = "خانواده";
        ws.Cells[1, 4].Value = "پروژه";
        ws.Cells[1, 5].Value = "تاریخ";
        ws.Cells[1, 6].Value = "ساعت";

        ws.Cells[1, 7].Value = "جمع اقلام";
        ws.Cells[1, 8].Value = "جمع تخفیف";
        ws.Cells[1, 9].Value = "درصد تخفیف";
        ws.Cells[1, 10].Value = "مبلغ تخفیف";
        ws.Cells[1, 11].Value = "مالیات";
        ws.Cells[1, 12].Value = "درصد مالیات";
        ws.Cells[1, 13].Value = "قیمت نهایی";
        ws.Cells[1, 14].Value = "توضیحات";

        ws.Cells[1, 15].Value = "نام محصول";
        ws.Cells[1, 16].Value = "قیمت واحد";
        ws.Cells[1, 17].Value = "تعداد";
        ws.Cells[1, 18].Value = "جمع قیمت";
        ws.Cells[1, 19].Value = "توضیحات آیتم";

        var invoices = await _uow.Invoices
            .IgnoreQueryFilters()
            .Include(x => x.Family)
            .Include(x => x.Project)
            .Include(x => x.InvoiceDetails)
            .ThenInclude(x => x.Product)
            .Where(x => x.TenantId == tenantId)
            .Where(x => !x.Deleted)
            .ToListAsync(ct);

        int row = 2;

        foreach (var inv in invoices)
        {
            var details = inv.InvoiceDetails?.ToList() ?? new List<InvoiceDetail>();
            int maxRows = Math.Max(details.Count, 1);
            int startRow = row;

            // Fill detail rows
            for (int i = 0; i < maxRows; i++)
            {
                var d = i < details.Count ? details[i] : null;

                ws.Cells[row, 15].Value = d?.Product?.Title;
                ws.Cells[row, 16].Value = d?.Price;
                ws.Cells[row, 17].Value = d?.Count;
                ws.Cells[row, 18].Value = d?.SumPrice;
                ws.Cells[row, 19].Value = d?.Description;

                row++;
            }

            // Fill invoice main info (merged)
            ws.Cells[startRow, 1].Value = inv.Id;
            ws.Cells[startRow, 2].Value = inv.InvoiceNumber;
            ws.Cells[startRow, 3].Value = inv.Family?.Title;
            ws.Cells[startRow, 4].Value = inv.Project?.Title;
            ws.Cells[startRow, 5].Value = inv.Date;
            ws.Cells[startRow, 6].Value = inv.CreationTime.TimeOfDay.ToTime();

            ws.Cells[startRow, 7].Value = inv.SumPrice;
            ws.Cells[startRow, 8].Value = inv.SumDiscount;
            ws.Cells[startRow, 9].Value = inv.DiscountPercent;
            ws.Cells[startRow, 10].Value = inv.DiscountPrice;
            ws.Cells[startRow, 11].Value = inv.TaxPrice;
            ws.Cells[startRow, 12].Value = inv.TaxPercent;
            ws.Cells[startRow, 13].Value = inv.FinalPrice;
            ws.Cells[startRow, 14].Value = inv.Description;

            // Merge invoice info columns
            for (int col = 1; col <= 14; col++)
            {
                ws.Cells[startRow, col, row - 1, col].Merge = true;
                ws.Cells[startRow, col, row - 1, col].Style.VerticalAlignment =
                    OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            }
        }
    }
    private async Task AddCostsSheetAsync(ExcelPackage package, int tenantId, CancellationToken ct)
    {
        var ws = package.Workbook.Worksheets.Add("هزینه ها");

        // Header
        ws.Cells[1, 1].Value = "شناسه هزینه";
        ws.Cells[1, 2].Value = "نوع هزینه";
        ws.Cells[1, 3].Value = "مبلغ";
        ws.Cells[1, 4].Value = "تاریخ";
        ws.Cells[1, 5].Value = "نوع پرداخت";
        ws.Cells[1, 6].Value = "پرداخت کننده";
        ws.Cells[1, 7].Value = "دریافت کننده";
        ws.Cells[1, 8].Value = "کد پیگیری";
        ws.Cells[1, 9].Value = "توضیحات";

        var costs = await _uow.Costs
            .IgnoreQueryFilters()
            .Include(x => x.ExpenseType)
            .Include(x => x.PayType)
            .Include(x => x.PayFrom)
            .Include(x => x.PayTo)
            .Where(x => x.TenantId == tenantId)
            .Where(x => !x.Deleted)
            .ToListAsync(ct);

        int row = 2;

        foreach (var c in costs)
        {
            ws.Cells[row, 1].Value = c.Id;
            ws.Cells[row, 2].Value = c.ExpenseType?.Title;
            ws.Cells[row, 3].Value = c.Price;
            ws.Cells[row, 4].Value = c.Date;
            ws.Cells[row, 5].Value = c.PayType?.Title;
            //$"{p.Editor.FirstName} {p.Editor.LastName}";
            if (c.PayFrom != null)
            {
                ws.Cells[row, 6].Value = $"{c.PayFrom.FirstName} {c.PayFrom.LastName}";
            }
            if (c.PayTo != null)
            {
                ws.Cells[row, 7].Value = $"{c.PayTo.FirstName} {c.PayTo.LastName}";
            }
            ws.Cells[row, 8].Value = c.TrackingCode;
            ws.Cells[row, 9].Value = c.Description;

            row++;
        }
    }
    private async Task AddTransactionsSheetAsync(ExcelPackage package, int tenantId, CancellationToken ct)
    {
        var ws = package.Workbook.Worksheets.Add("پرداختی ها");

        // Header
        ws.Cells[1, 1].Value = "شناسه پرداخت";
        ws.Cells[1, 2].Value = "خانواده";
        ws.Cells[1, 3].Value = "پروژه";
        ws.Cells[1, 4].Value = "نوبت";
        ws.Cells[1, 5].Value = "فاکتور";

        ws.Cells[1, 6].Value = "بدهکار";
        ws.Cells[1, 7].Value = "بستانکار";
        ws.Cells[1, 8].Value = "واحد مبلغ";

        ws.Cells[1, 9].Value = "تاریخ شمسی";
        ws.Cells[1, 10].Value = "تاریخ میلادی";

        ws.Cells[1, 11].Value = "نوع پرداخت";
        ws.Cells[1, 12].Value = "بابت";
        ws.Cells[1, 13].Value = "بانک/صندوق";

        ws.Cells[1, 14].Value = "کد پیگیری";
        ws.Cells[1, 15].Value = "توضیحات";

        var transactions = await _uow.Transactions
            .IgnoreQueryFilters()
            .Include(x => x.Family)
            .Include(x => x.Project)
            .Include(x => x.Schedule)
            .Include(x => x.Invoice)
            .Include(x => x.PayType)
            .Include(x => x.CashBank)
            .Where(x => x.TenantId == tenantId)
            .Where(x => !x.Deleted)
            .ToListAsync(ct);

        int row = 2;

        foreach (var t in transactions)
        {
            ws.Cells[row, 1].Value = t.Id;
            ws.Cells[row, 2].Value = t.Family?.Title;
            ws.Cells[row, 3].Value = t.Project?.Title;
            ws.Cells[row, 4].Value = t.Schedule?.Id;
            ws.Cells[row, 5].Value = t.Invoice?.InvoiceNumber;

            ws.Cells[row, 6].Value = t.BedPrice;
            ws.Cells[row, 7].Value = t.BesPrice;
            ws.Cells[row, 8].Value = t.PriceUnit;

            ws.Cells[row, 9].Value = t.Date;
            ws.Cells[row, 10].Value = t.MiladiDate.Date;

            ws.Cells[row, 11].Value = t.PayType?.Title;
            ws.Cells[row, 12].Value = t.PayRegard.ToPersian();
            ws.Cells[row, 13].Value = t.CashBank?.Title;

            ws.Cells[row, 14].Value = t.TrackingCode;
            ws.Cells[row, 15].Value = t.Description;

            row++;
        }
    }
}