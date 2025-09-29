namespace Studio.Application.Features.Products.Commands.Shared;

public interface IProductUpsert
{
    public string Title { get; set; }
    public int GroupId { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal? BuyPrice { get; set; }
}