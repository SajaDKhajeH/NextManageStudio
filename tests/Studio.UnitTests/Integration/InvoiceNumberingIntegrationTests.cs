using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Invoices;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>PERSIST-02, opt-in, rolled back: the next number counts soft-deleted invoices and needs the lock.</summary>
public class InvoiceNumberingIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Next_number_is_above_every_invoice_including_soft_deleted()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        const int tenantId = 2;

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, new Tenant(tenantId));
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        var maxIncludingDeleted = await db.Set<Invoice>().IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).MaxAsync(x => (int?)x.InvoiceNumber) ?? 0;

        await using var tx = await uow.BeginTransactionAsync(default);
        var invoice = new Invoice();
        await InvoiceNumbering.AssignAsync(uow, invoice, tenantId, default);
        await tx.RollbackAsync();

        Assert.Equal(maxIncludingDeleted + 1, invoice.InvoiceNumber);
    }

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }
}
