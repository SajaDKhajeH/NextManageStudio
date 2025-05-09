namespace Studio.Application.Dtos;

public class ItemComboBoxDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
}
public class ItemComboBoxDto<T>
{
    public T Id { get; set; }
    public string Title { get; set; }
}
