using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class ProductGroupSeed
{
    public static ProductGroup[] Get()
    {
        return
        [
            new ProductGroup { Id = 4, Title = "شاسی", Active = true, CreatedById = Guid.Empty, CreationTime = DateTime.Parse("2024-12-02T22:16:01.913"), Deleted = false, Description = null },
            new ProductGroup { Id = 5, Title = "قاب", Active = true, CreatedById = Guid.Empty, CreationTime = DateTime.Parse("2024-12-02T22:16:07.803"), Deleted = false, Description = null },
            new ProductGroup { Id = 6, Title = "چاپ", Active = true, CreatedById = Guid.Empty, CreationTime = DateTime.Parse("2024-12-02T22:16:15.430"), Deleted = false, Description = null },
            new ProductGroup { Id = 7, Title = "آلبوم", Active = true, CreatedById = Guid.Empty, CreationTime = DateTime.Parse("2024-12-17T10:12:18.200"), Deleted = false, Description = null },
            new ProductGroup { Id = 8, Title = "ترکیبی", Active = true, CreatedById = Guid.Empty, CreationTime = DateTime.Parse("2024-12-17T10:12:24.717"), Deleted = false, Description = null },
            new ProductGroup { Id = 9, Title = "فایل ادیت شده", Active = true, CreatedById = Guid.Empty, CreationTime = DateTime.Parse("2024-12-22T12:10:47.947"), Deleted = false, Description = null }
        ];
    }
}
