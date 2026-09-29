namespace Studio.Shared.Dtos.SettingJsons;

public class FastRegisterJsonModel
{
    public string Name { get; set; } = default!;
    public int Priority { get; set; }
    public bool IsVisible { get; set; }
    public bool IsCollapsed { get; set; }
}