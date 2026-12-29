using System.ComponentModel.DataAnnotations;

namespace Studio.Domain.Enums;

public enum LogTypes : byte
{
    [Display(Name = "ویرایش پروژه")]
    EditProject = 1,

    [Display(Name = "تغییر وضعیت پروژه")]
    ProjectStatusChange = 2,

    [Display(Name = "مراحل آماده سازی عکس")]
    DesignerStepChange = 3,

    [Display(Name = "مراحل آماده سازی فیلم")]
    EditorStepChange = 4,

    [Display(Name = "مراحل آماده سازی آلبوم")]
    AlbumStepChange = 5,

    [Display(Name = "ثبت دستی تغییرات")]
    ManualLog = 6,

    [Display(Name = "برگشت به مرحله قبل")]
    StageReturn = 7,
}