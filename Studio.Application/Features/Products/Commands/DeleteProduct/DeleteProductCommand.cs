namespace Studio.Application.Features.Products.Commands.DeleteProduct;

public record DeleteProductCommand(long ProductId) : IRequest<Result>; 