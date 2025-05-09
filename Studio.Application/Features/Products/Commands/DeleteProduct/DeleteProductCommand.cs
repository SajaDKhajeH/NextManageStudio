namespace Studio.Application.Features.Products.Commands.DeleteProduct;

public record DeleteProductCommand(Guid ProductId) : IRequest<Result>; 