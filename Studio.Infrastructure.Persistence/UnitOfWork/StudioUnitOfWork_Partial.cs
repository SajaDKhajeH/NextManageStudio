using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Context;

public partial class StudioUnitOfWork
{
    public DbSet<User> Users => _context.Set<User>();
    public DbSet<Role> Roles => _context.Set<Role>();
}