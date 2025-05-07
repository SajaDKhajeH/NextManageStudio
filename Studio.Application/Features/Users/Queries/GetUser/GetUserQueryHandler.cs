namespace Studio.Application.Features.Users.Queries.GetUser;

public class GetUserQueryHandler(IStudioUnitOfWork applicationUnitOfWork)
    : IRequestHandler<GetUserQuery, GetUserDto>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<GetUserDto> Handle(GetUserQuery request,
                                         CancellationToken cancellationToken = default)
      => await _uow.Users
                   .Select(x => new GetUserDto(x.Id, x.Gender, x.Address))
                   .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
}