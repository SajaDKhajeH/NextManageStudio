using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class CategorySeed
{
    public static Category[] Get()
    {
        return
        [
            new Category { Id = ((short)Categories.NoCategory), Title = "بدون دسته بندی" },
            new Category { Id = ((short)Categories.DiscoveryMethod), Title = "نحوه آشنایی" },
            new Category { Id = ((short)Categories.PayType), Title = "نحوه پرداخت",IsSystemic = true },
            new Category { Id = ((short)Categories.HospitalOfBirth), Title = " بیمارستان محل تولد" },
            new Category { Id = ((short)Categories.ExpenseType), Title = "نوع هزینه" },
            new Category { Id = ((short)Categories.Location), Title = "لوکیشن" },
            new Category { Id = ((short)Categories.Hall), Title = "سالن عکاسی" },
            new Category { Id = ((short)Categories.FundAndBank), Title = "صندوق و بانک"},
            new Category { Id = ((short)Categories.ProjectType), Title = "نوع پروژه"},
            new Category { Id = ((short)Categories.ProductGroup), Title = "گروه محصول"},
            new Category { Id = ((short)Categories.ProjectMaterial), Title = "تجهیزات پروژه"},
            new Category { Id = ((short)Categories.ScheduleCancelationReason), Title = "علت لغو نوبت"},
            new Category { Id = ((short)Categories.FailedProjectReason), Title = "علت عدم موفقیت پروژه"},
            new Category { Id = ((short)Categories.DesignerSteps), Title = "مراحل آماده سازی عکس"},
            new Category { Id = ((short)Categories.EditorSteps), Title = "مراحل آماده سازی فیلم"},
            new Category { Id = ((short)Categories.AlbumSteps), Title = "مراحل آماده سازی آلبوم"},
            new Category { Id = ((short)Categories.AlbumSize), Title = "سایز آلبوم"},
            new Category { Id = ((short)Categories.AlbumType), Title = "نوع آلبوم"},
            new Category { Id = ((short)Categories.TrackType), Title = "نوع پیگیری"},
            new Category { Id = ((short)Categories.TrackFailureReason), Title = "علت عدم موفقیت پرونده پیگیری"},
            new Category { Id = ((short)Categories.BookingMethod), Title = "طریقه نوبت‌گیری"},
        ];
    }
}
