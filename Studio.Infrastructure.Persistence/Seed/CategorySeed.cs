using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class CategorySeed
{
    public static Category[] Get()
    {
        return
        [
            new Category { Id = 6, Title = "نحوه آشنایی" },
            new Category { Id = 10, Title = "موضوع عکاسی" },
            new Category { Id = 12, Title = " بیمارستان محل تولد" },
            new Category { Id = 13, Title = "نوع هزینه" },
            new Category { Id = 15, Title = "لوکیشن" }
        ];
    }
}
