namespace Studio.Application.Features.Families.Queries.GetFamilyNotification;

public class GetFamilyNotificationDto
{
    public bool IsNotificationActive { get; set; }
    public string NotificationText { get; set; }
    public bool FatherHasMobile { get; set; }
    public string FatherName { get; set; } = "نامشخص";
    public bool MotherHasMobile { get; set; }
    public string MotherName { get; set; } = "نامشخص";

}
