namespace Studio.Application.Dtos;

public class PersonForSendSMS
{
    public long UserRoleId { get; set; }
    public long Id { get; set; }
    public int TenantId { get; set; }
    public string FamilyTitle { get; set; }
    public string PersonTitle { get; set; }
    public string Mobile { get; set; }
}
