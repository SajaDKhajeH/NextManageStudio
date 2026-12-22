using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Contracts;
using Studio.Application.Features.Finance.Queries;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Contracts;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>ذخیره قالب دارای جدول خدمات، خواندن دوباره و چاپ دو فاکتور روی SQL Server.</summary>
public class ContractInvoiceIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Caller : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
        public void SetTenant(TenantContext tenant) => Id = tenant.TenantId;
    }

    /// <summary>خلاصه مالی پروژه موضوع این تست نیست.</summary>
    private sealed class NoSummary : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => Task.FromResult((TResponse)(object)Result<ProjectSummaryDto>.NotFound("-"));
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static byte[] Template()
    {
        static TableCell Cell(string text) => new(new Paragraph(new Run(new Text(text))));
        static TableRow Row(params string[] cells) => new(cells.Select(Cell));
        using var ms = new MemoryStream();
        using (var d = WordprocessingDocument.Create(ms, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
        {
            d.AddMainDocumentPart().Document = new Document(new Body(
                new Paragraph(new Run(new Text("آقای ........"))),
                new Table(new TableGrid(new GridColumn(), new GridColumn(), new GridColumn()),
                    Row("شرح خدمات", "تعداد", "جمع کل"), Row("", "", ""), Row("", "", "")),
                new Paragraph(),
                // فقط یک عنوان آشنا دارد؛ سرور آن را جدول خدمات نمی‌شناسد.
                new Table(new TableGrid(new GridColumn(), new GridColumn()), Row("شرح", "الف"), Row("متن", "متن"))));
        }
        return ms.ToArray();
    }

    [Fact]
    public async Task Save_get_and_render_put_every_invoice_in_its_own_table()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var tenant = new Tenant();
        var user = new Caller();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("contract test", "09120000000", $"ctr-{Guid.NewGuid():N}"[..20] + ".test", "contract test", ""), default);
            Assert.True(created.Success, created.Message);
            tenant.Id = created.Data.TenantId;
            uow.UseTenant(tenant.Id);
            user.UserId = (await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenant.Id && x.UserName == "admin")).Id;

            var family = new Family { Title = "خانواده", Active = true, Address = "", CreatedById = user.UserId };
            db.Add(family);
            var group = new Item { Title = "گروه", CategoryId = (short)Categories.ProjectType, CreatedById = user.UserId };
            db.Add(group);
            await db.SaveChangesAsync();
            var product = new Product { Title = "عکاسی", GroupId = group.Id, CreatedById = user.UserId };
            db.Add(product);
            var status = await db.Set<ProjectStatus>().FirstAsync();
            var project = new Project { Title = "پروژه", Code = "C-1", FamilyId = family.Id, StatusId = status.Id, CreatedById = user.UserId };
            db.Add(project);
            await db.SaveChangesAsync();
            foreach (var number in new[] { 2, 1 })
                db.Add(new Invoice
                {
                    Guid = Guid.NewGuid(), FamilyId = family.Id, ProjectId = project.Id, InvoiceNumber = number,
                    Date = $"1405/09/0{number}", DateMiladi = new DateTime(2026, 11, 20 + number), SumPrice = 2000, CreatedById = user.UserId,
                    InvoiceDetails = [new InvoiceDetail { ProductId = product.Id, Count = 2, Price = 1000, SumPrice = 2000, CreatedById = user.UserId }]
                });
            await db.SaveChangesAsync();

            var engine = new OpenXmlContractEngine();
            var analyzed = await new AnalyzeContractHandler(uow, engine).Handle(
                new AnalyzeContractCommand("a.docx", Convert.ToBase64String(Template()), null), default);
            Assert.True(analyzed.Success, analyzed.Message);
            var table = Assert.Single(analyzed.Data.Slots, s => s.Kind == "table");

            var saved = await new SaveContractTemplateHandler(uow, engine).Handle(new SaveContractTemplateCommand
            {
                AnalysisId = analyzed.Data.AnalysisId, Title = "قالب", InvoicePlacement = "table",
                Mappings =
                [
                    new ContractMappingDto { SlotId = "table:1", Kind = "table", Mode = "skip" },
                    new ContractMappingDto
                    {
                        SlotId = table.SlotId, Kind = "table", Mode = "invoices", ShowTotals = true,
                        Columns = [new() { Index = 0, Column = "title" }, new() { Index = 1, Column = "count" }, new() { Index = 2, Column = "total" }]
                    }
                ]
            }, default);
            Assert.True(saved.Success, saved.Message);

            var got = await new GetContractTemplateHandler(uow).Handle(new GetContractTemplateQuery(saved.Data.Id), default);
            Assert.True(got.Success, got.Message);
            Assert.Equal("table", got.Data.Analysis.InvoicePlacement);
            Assert.Contains(got.Data.Analysis.Slots, s => s.SlotId == "table:1");
            Assert.Equal("table:1", got.Data.Analysis.Blocks.Where(b => b.Type == "table").ElementAt(1).TableSlotId);
            var mapping = Assert.Single(got.Data.Mappings, m => m.SlotId == table.SlotId);
            Assert.Equal(["title", "count", "total"], mapping.Columns.Select(c => c.Column));

            var resolver = new ContractValueResolver(uow, tenant, user, new NoSummary());
            var rendered = await new RenderContractHandler(uow, resolver, engine, user, NullLogger<RenderContractHandler>.Instance).Handle(
                new RenderContractCommand { ProjectId = project.Id, TemplateId = saved.Data.Id, Format = "docx" }, default);
            Assert.True(rendered.Success, rendered.Message);
            Assert.StartsWith("قرارداد_C-1_خانواده_", rendered.Data.FileName);
            Assert.EndsWith(".docx", rendered.Data.FileName);
            var pdf = await new RenderContractHandler(uow, resolver, engine, user, NullLogger<RenderContractHandler>.Instance).Handle(
                new RenderContractCommand { ProjectId = project.Id, TemplateId = saved.Data.Id, Format = "pdf" }, default);
            Assert.False(pdf.Success);
            var file = await new GetContractFileHandler(uow).Handle(new GetContractFileQuery(rendered.Data.PrintId), default);
            Assert.Equal((ContractTypes.Docx, rendered.Data.FileName), (file.Data.ContentType, file.Data.FileName));

            using var ms = new MemoryStream(file.Data.Content);
            using var doc = WordprocessingDocument.Open(ms, false);
            var body = doc.MainDocumentPart!.Document.Body!;
            Assert.Equal(3, body.Elements<Table>().Count()); // دو فاکتور + جدول دست‌نخورده
            var headings = body.Elements<Paragraph>().Select(p => p.InnerText).Where(t => t.StartsWith("فاکتور")).ToList();
            Assert.Equal(["فاکتور شماره ۱ – تاریخ ۱۴۰۵/۰۹/۰۱", "فاکتور شماره ۲ – تاریخ ۱۴۰۵/۰۹/۰۲"], headings);
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
