using Studio.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Studio.Infrastructure.Persistence.Context;

public partial class ApplicationUnitOfWork
{
    public DbSet<User> Users => _context.Set<User>();
}