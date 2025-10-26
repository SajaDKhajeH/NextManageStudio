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
    EditorStepChange = 4

}