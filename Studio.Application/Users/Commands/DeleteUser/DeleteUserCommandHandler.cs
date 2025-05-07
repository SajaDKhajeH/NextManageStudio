using Studio.Application.Users.Commands.CreateUser;
using Studio.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Application.Users.Commands.DeleteUser
{
    public class DeleteUserCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
        : IRequestHandler<DeleteUserCommand, Result>
    {
        private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

        public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken = default)
        {
            var user = await _uow.Users.FindAsync(request.UserId);
            _uow.Users.Remove(user);
            return await _uow.SaveChangesAsync(cancellationToken);
        }
    }
}
