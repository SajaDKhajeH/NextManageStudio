namespace Studio.Domain.Enums;

public enum Categories : short
{
    NoCategory = 0,
    DiscoveryMethod = 10,//نحوه آشنایی
    PayType = 20,//نحوه پرداخت
    ClipType = 30,//نوع کلیپ/ویدیو
    HospitalOfBirth = 40,// بیمارستان محل تولد
    ExpenseType = 50,//نوع هزینه
    Location = 60,//لوکیشن
    Hall = 65,//سالن
    FundAndBank = 70,//صندوق و بانک
    ProjectType = 80,//نوع پروژه
    ProductGroup = 85,//گروه محصول
    ProjectMaterial = 90,//تجهیزات پروژه
    ScheduleCancelationReason = 100,//علت لغو نوبت
    FailedProjectReason = 110,//علت عدم موفقیت پروژه
    DesignerSteps = 120,//مراحل آماده سازی عکس
    EditorSteps = 130,//مراحل آماده سازی فیلم
    AlbumSteps = 140,//مراحل آماده سازی آلبوم
    AlbumSize = 150,//سایز آلبوم
    AlbumType = 160,//نوع آلبوم
    TrackType = 170,//نوع پیگیری
    TrackFailureReason = 180,//علت عدم موفقیت پرونده پیگیری
    BookingMethod = 190,//طریقه نوبت‌گیری
}
