namespace Studio.Shared.Constants;

public static class ProjectTabs
{
    /*
    {
        "projectTabs": ["payments", "photos", "videos", "locations", "appointments", "equipment", "sms", "tags", "logs", "checklist"],
        "features": []
    }
     */
    public const string Payments = "payments";
    public const string Photos = "photos";
    public const string Videos = "videos";
    public const string Locations = "locations";
    public const string Appointments = "appointments";
    public const string Equipment = "equipment";
    public const string Sms = "sms";
    public const string Tags = "tags";
    public const string Logs = "logs";
    public const string Checklist = "checklist";

    public static readonly IReadOnlyList<string> All =
    [
        Payments, Photos, Videos, Locations,
        Appointments, Equipment, Sms, Tags, Logs, Checklist
    ];
}