 namespace Studio.Domain.Enums;

public enum Categories : short
{
    NoCategory = 0,
    DiscoveryMethod = 10,//نحوه آشنایی
    PayType = 20,//نحوه پرداخت
    HospitalOfBirth = 40,// بیمارستان محل تولد
    ExpenseType = 50,//نوع هزینه
    Location = 60,//لوکیشن
    FundAndBank = 70,//صندوق و بانک
    ProjectType = 80,//نوع پروژه
    ProductGroup = 85,//گروه محصول
    ProjectMaterial = 90,//تجهیزات پروژه
    ScheduleCancelationReason = 100,//علت لغو نوبت
    FailedProjectReason = 110,//علت عدم موفقیت پروژه
    DesignerSteps = 120,//مراحل آماده سازی عکس
    EditorSteps = 130,//مراحل آماده سازی فیلم
}
