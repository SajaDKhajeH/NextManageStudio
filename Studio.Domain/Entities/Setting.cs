namespace Studio.Domain.Entities;

public class Setting
{
    public short Id { get; set; }
    public int TenantId { get; set; }
    public string Key { get; set; }
    public string Value { get; set; }
}
