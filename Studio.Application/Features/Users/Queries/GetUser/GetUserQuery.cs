namespace Studio.Application.Features.Users.Queries.GetUser;

public record GetUserQuery(Guid Id) : IRequest<Result<GetUserDto>>;