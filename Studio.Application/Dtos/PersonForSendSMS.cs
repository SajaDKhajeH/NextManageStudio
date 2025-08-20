namespace Studio.Application.Dtos;

public class PersonForSendSMS
{
    public Guid Id { get; set; }
    public int TenantId { get; set; }
    public string FamilyTitle { get; set; }
    public string Mobile { get; set; }
}
