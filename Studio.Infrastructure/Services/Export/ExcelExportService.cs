using OfficeOpenXml;
using Studio.Application.Common;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Services.Export
{
    public class ExcelExportService
    {
        private readonly IStudioUnitOfWork _uow;
        public ExcelExportService(IStudioUnitOfWork uow)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            _uow = uow;
        }

        /// <summary>
        /// خروجی کامل اطلاعات مشتری شامل پروژه‌ها، فاکتورها و قوانین پذیرفته‌شده
        /// </summary>
        public byte[] ExportCustomerData(Tenant tenant)
        {
            using var package = new ExcelPackage();

            AddCustomerSheet(package, tenant);
            //AddProjectsSheet(package, tenant.Projects);
            //AddInvoicesSheet(package, customer.Invoices);
            //AddInvoiceDetailsSheet(package, customer.Invoices);
            //AddAcceptedRulesSheet(package, customer.Projects);
            //AddTransactionsSheet(package, customer.Transactions);

            return package.GetAsByteArray();
        }

        private void AddCustomerSheet(ExcelPackage package, Tenant tenant)
        {
            var ws = package.Workbook.Worksheets.Add("مشتری");
            ws.Cells[1, 1].Value = "شناسه";
            ws.Cells[1, 2].Value = "نام";
            ws.Cells[1, 3].Value = "موبایل";
            ws.Cells[1, 4].Value = "آدرس";

            ws.Cells[2, 1].Value = tenant.Id;
            ws.Cells[2, 2].Value = tenant.FullName;
            ws.Cells[2, 3].Value = tenant.Mobile;
            ws.Cells[2, 4].Value = tenant.Address;
        }

        private void AddProjectsSheet(ExcelPackage package, ICollection<Project> projects)
        {
            var ws = package.Workbook.Worksheets.Add("پروژه‌ها");
            ws.Cells[1, 1].Value = "شناسه پروژه";
            ws.Cells[1, 2].Value = "عنوان";
            ws.Cells[1, 3].Value = "نوع";
            ws.Cells[1, 4].Value = "تاریخ شروع";
            ws.Cells[1, 5].Value = "وضعیت";

            int row = 2;
            foreach (var p in projects)
            {
                ws.Cells[row, 1].Value = p.Id;
                ws.Cells[row, 2].Value = p.Title;
                ws.Cells[row, 3].Value = p.ProjectType?.Title;
                ws.Cells[row, 4].Value = p.StartDateMiladi.ToString("yyyy-MM-dd");
                ws.Cells[row, 5].Value = p.Status?.Title;
                row++;
            }
        }

        private void AddInvoicesSheet(ExcelPackage package, ICollection<Invoice> invoices)
        {
            var ws = package.Workbook.Worksheets.Add("فاکتورها");
            ws.Cells[1, 1].Value = "شماره فاکتور";
            ws.Cells[1, 2].Value = "تاریخ";
            ws.Cells[1, 3].Value = "مبلغ کل";
            ws.Cells[1, 4].Value = "مالیات";
            ws.Cells[1, 5].Value = "تخفیف";
            ws.Cells[1, 6].Value = "مبلغ نهایی";

            int row = 2;
            foreach (var inv in invoices)
            {
                ws.Cells[row, 1].Value = inv.InvoiceNumber;
                ws.Cells[row, 2].Value = inv.DateMiladi.ToString("yyyy-MM-dd");
                ws.Cells[row, 3].Value = inv.SumPrice;
                ws.Cells[row, 4].Value = inv.TaxPrice;
                ws.Cells[row, 5].Value = inv.SumDiscount;
                ws.Cells[row, 6].Value = inv.FinalPrice;
                row++;
            }
        }

        private void AddInvoiceDetailsSheet(ExcelPackage package, ICollection<Invoice> invoices)
        {
            var ws = package.Workbook.Worksheets.Add("جزئیات فاکتور");
            ws.Cells[1, 1].Value = "شناسه فاکتور";
            ws.Cells[1, 2].Value = "محصول";
            ws.Cells[1, 3].Value = "تعداد";
            ws.Cells[1, 4].Value = "قیمت واحد";
            ws.Cells[1, 5].Value = "جمع قیمت";

            int row = 2;
            foreach (var inv in invoices)
            {
                foreach (var detail in inv.InvoiceDetails)
                {
                    ws.Cells[row, 1].Value = inv.InvoiceNumber;
                    ws.Cells[row, 2].Value = detail.Product?.Title;
                    ws.Cells[row, 3].Value = detail.Count;
                    ws.Cells[row, 4].Value = detail.Price;
                    ws.Cells[row, 5].Value = detail.SumPrice;
                    row++;
                }
            }
        }

        private void AddAcceptedRulesSheet(ExcelPackage package, ICollection<Project> projects)
        {
            var ws = package.Workbook.Worksheets.Add("قوانین پذیرفته‌شده");
            ws.Cells[1, 1].Value = "شناسه پروژه";
            ws.Cells[1, 2].Value = "نوع پروژه";
            ws.Cells[1, 3].Value = "متن قوانین";

            int row = 2;
            foreach (var p in projects)
            {
                foreach (var rule in p.ProjectDescs) // یا ProjectAcceptedRule اگر نگه‌داری می‌کنی
                {
                    ws.Cells[row, 1].Value = p.Id;
                    ws.Cells[row, 2].Value = p.ProjectType?.Title;
                    ws.Cells[row, 3].Value = rule.Desc;
                    row++;
                }
            }
        }

        private void AddTransactionsSheet(ExcelPackage package, ICollection<Transaction> transactions)
        {
            var ws = package.Workbook.Worksheets.Add("تراکنش‌ها");
            ws.Cells[1, 1].Value = "شناسه تراکنش";
            ws.Cells[1, 2].Value = "تاریخ";
            ws.Cells[1, 3].Value = "بدهکار";
            ws.Cells[1, 4].Value = "بستانکار";
            ws.Cells[1, 5].Value = "توضیحات";

            int row = 2;
            foreach (var t in transactions)
            {
                ws.Cells[row, 1].Value = t.Id;
                ws.Cells[row, 2].Value = t.MiladiDate.ToShamsi();
                ws.Cells[row, 3].Value = t.BedPrice.ToString("#,#").ToPersianNumber();
                ws.Cells[row, 4].Value = t.BesPrice.ToString("#,#").ToPersianNumber();
                ws.Cells[row, 5].Value = t.Description;
                row++;
            }
        }
    }
}