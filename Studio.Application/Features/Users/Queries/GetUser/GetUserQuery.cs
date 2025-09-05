namespace Studio.Application.Features.Users.Queries.GetUser;

public record GetUserQuery(long Id) : IRequest<Result<GetUserDto>>;