using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Seed;

internal class TenantSeed
{
    public static Tenant[] Get()
    {
        return
        [
            new Tenant
            {
                Id = 1,
                Active = true,
                ApiKey = "SajadAPIkEYYYYy",
                BusinessName = "مدیر کل سیستم",
                CreationTime = DateTime.Parse("2025-05-09 14:26:15.017"),
                DomainName = "localhost",
                Mobile = "09132391801",
                FullName = "سجاد خواجه",
                WebsiteUrl = "https://localhost:44393"
            },
        ];
    }
}
