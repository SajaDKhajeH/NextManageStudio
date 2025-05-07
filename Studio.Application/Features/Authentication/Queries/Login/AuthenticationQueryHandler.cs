namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(IStudioUnitOfWork unitOfWork)
    : IRequestHandler<LoginQuery, LoginUserDto>
{
    private readonly IStudioUnitOfWork _uow = unitOfWork;

    public async Task<LoginUserDto> Handle(LoginQuery request,
                                      CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.Where(x => x.UserName == request.Username
                                             && x.Password == request.Password)
                                  .Select(x => new LoginUserDto(x.Address, x.FirstName, x.LastName))
                                  .FirstOrDefaultAsync(cancellationToken);
        return user ?? null;
    }
}

