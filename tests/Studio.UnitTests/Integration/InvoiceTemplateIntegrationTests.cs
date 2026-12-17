using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Invoices.Templates;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>Save (create, then replace in place), read back and print data of the invoice template on SQL Server.</summary>
public class InvoiceTemplateIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
        public void SetTenant(TenantContext tenant) => Id = tenant.TenantId;
    }

    private static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
        0, 0, 0x09, 0xB0, 0, 0, 0x0D, 0xB4
    ];

    [Fact]
    public async Task Save_replace_and_print_data()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var tenant = new Tenant();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("invoice tpl", "09120000000", $"inv-{Guid.NewGuid():N}"[..20] + ".test", "invoice tpl", ""), default);
            Assert.True(created.Success, created.Message);
            tenant.Id = created.Data.TenantId;
            uow.UseTenant(tenant.Id);
            var userId = (await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenant.Id && x.UserName == "admin")).Id;

            var empty = await new GetInvoiceTemplateHandler(uow).Handle(new GetInvoiceTemplateQuery(), default);
            Assert.True(empty.Success);
            Assert.False(empty.Data.Exists);

            var layout = new InvoiceLayout { Fields = [new() { Key = "invoice.number", X = .1, Y = .1, W = .2, H = .03 }] };
            var save = new SaveInvoiceTemplateHandler(uow, tenant);
            var first = await save.Handle(new SaveInvoiceTemplateCommand
            {
                ImageBase64 = Convert.ToBase64String(Png), PaperSize = "A4", Orientation = "portrait", Layout = layout
            }, default);
            Assert.True(first.Success, first.Message);
            // Without a new image the stored one stays, and there is still one row.
            var second = await save.Handle(new SaveInvoiceTemplateCommand { PaperSize = "A5", Orientation = "portrait", Layout = layout }, default);
            Assert.True(second.Success, second.Message);
            Assert.Equal(1, await uow.InvoiceTemplates.CountAsync());

            var got = await new GetInvoiceTemplateHandler(uow).Handle(new GetInvoiceTemplateQuery(), default);
            Assert.Equal(("A5", 2480, "invoice.number"), (got.Data.Template.PaperSize, got.Data.Template.ImageWidth, got.Data.Template.Layout.Fields[0].Key));
            var image = await new GetInvoiceTemplateImageHandler(uow).Handle(new GetInvoiceTemplateImageQuery(), default);
            Assert.Equal(Png, image.Data.Content);

            // Removing leaves no template; a new upload revives the same row.
            var removed = await new DeleteInvoiceTemplateHandler(uow).Handle(new DeleteInvoiceTemplateCommand(), default);
            Assert.True(removed.Success, removed.Message);
            Assert.False((await new GetInvoiceTemplateHandler(uow).Handle(new GetInvoiceTemplateQuery(), default)).Data.Exists);
            Assert.False((await new GetInvoiceTemplateImageHandler(uow).Handle(new GetInvoiceTemplateImageQuery(), default)).Success);
            Assert.False((await save.Handle(new SaveInvoiceTemplateCommand { PaperSize = "A4", Orientation = "portrait", Layout = layout }, default)).Success);
            var again = await save.Handle(new SaveInvoiceTemplateCommand
            {
                ImageBase64 = Convert.ToBase64String(Png), PaperSize = "A4", Orientation = "portrait", Layout = layout
            }, default);
            Assert.True(again.Success, again.Message);
            Assert.True((await new GetInvoiceTemplateHandler(uow).Handle(new GetInvoiceTemplateQuery(), default)).Data.Exists);
            var row = Assert.Single(await uow.InvoiceTemplates.IgnoreQueryFilters().Where(x => x.TenantId == tenant.Id).ToListAsync());
            Assert.False(row.Deleted);

            var family = new Family { Title = "خانواده", Active = true, Address = "نشانی", CreatedById = userId };
            db.Add(family);
            var group = new Item { Title = "گروه", CategoryId = (short)Categories.ProjectType, CreatedById = userId };
            db.Add(group);
            await db.SaveChangesAsync();
            var product = new Product { Title = "عکاسی", GroupId = group.Id, CreatedById = userId };
            db.Add(product);
            var status = await db.Set<ProjectStatus>().FirstAsync();
            var project = new Project { Title = "پروژه", Code = "C-1", FamilyId = family.Id, StatusId = status.Id, CreatedById = userId };
            db.Add(project);
            await db.SaveChangesAsync();

            var invoices = new long?[] { project.Id, null }.Select((projectId, i) => new Invoice
            {
                Guid = Guid.NewGuid(), FamilyId = family.Id, ProjectId = projectId, InvoiceNumber = i + 1,
                Date = "1405/09/01", DateMiladi = new DateTime(2026, 11, 22), SumPrice = 2000, SumDiscount = 500, CreatedById = userId,
                InvoiceDetails = [new InvoiceDetail { ProductId = product.Id, Count = 2, Price = 1000, SumPrice = 2000, CreatedById = userId }]
            }).ToList();
            db.AddRange(invoices);
            await db.SaveChangesAsync();

            var print = new GetInvoiceTemplatePrintDataHandler(uow, tenant);
            foreach (var invoice in invoices)
            {
                var data = await print.Handle(new GetInvoiceTemplatePrintDataQuery(invoice.Id), default);
                Assert.True(data.Success, data.Message);
                Assert.Equal("1500", data.Data.Values["invoice.payable"].Split('.')[0]);
                Assert.Equal("خانواده", data.Data.Values["customer.title"]);
                Assert.Equal(invoice.ProjectId != null, data.Data.Values.ContainsKey("project.title"));
                var item = Assert.Single(data.Data.Items);
                Assert.Equal(("عکاسی", 2), (item.Title, item.Qty));
            }

            // Another studio sees neither the template nor the invoice.
            tenant.Id += 1000;
            uow.UseTenant(tenant.Id);
            db.ChangeTracker.Clear();
            Assert.False((await new GetInvoiceTemplateHandler(uow).Handle(new GetInvoiceTemplateQuery(), default)).Data.Exists);
            Assert.False((await print.Handle(new GetInvoiceTemplatePrintDataQuery(invoices[0].Id), default)).Success);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
