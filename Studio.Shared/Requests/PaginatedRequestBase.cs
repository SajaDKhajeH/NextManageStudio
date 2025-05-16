namespace Studio.Shared.Requests;

public abstract class PaginatedRequestBase
{
    public int PageIndex { get; set; } = 0;
    public int PageSize { get; set; } = 10;
    public string? SearchText { get; set; } = string.Empty;
}