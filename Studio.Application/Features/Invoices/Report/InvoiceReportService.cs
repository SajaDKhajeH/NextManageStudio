using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Application.Features.Invoices.Report
{
    internal class InvoiceReportService(IStudioUnitOfWork uow)
    {
        public async Task<byte[]> GenerateReportAsync(CancellationToken cancellationToken)
        {
            //// Step 1: Load tenant data from the database
            //var tenants = await uow.Invoices.ToListAsync(cancellationToken);

            //// Step 2: Load and design the Stimulsoft report
            //var report = new StiReport();

            //// Design the report layout using a .mrt template (defined in Stimulsoft Designer)
            //// Assume we have a TenantReport.mrt template in the `Reports` directory
            //var reportTemplatePath = Path.Combine(Directory.GetCurrentDirectory(), "Reports", "TenantReport.mrt");

            //if (!File.Exists(reportTemplatePath))
            //{
            //    throw new FileNotFoundException("The TenantReport.mrt file was not found.");
            //}

            //report.Load(reportTemplatePath);

            //// Step 3: Add the tenant data to the report
            //report.RegBusinessObject("TenantData", tenants);

            //// Step 4: Render the report and export as PDF
            //report.Render();
            //var pdfStream = new MemoryStream();
            //report.ExportDocument(StiExportFormat.Pdf, pdfStream);

            //// Return the PDF data as a byte array
            //return pdfStream.ToArray();
            return null;
        }
    }
}
