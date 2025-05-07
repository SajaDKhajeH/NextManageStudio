using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Context;

public partial class StudioUnitOfWork
{
    public DbSet<User> Users => _context.Set<User>();
    public DbSet<Role> Roles => _context.Set<Role>();
    public DbSet<Item> Items => _context.Set<Item>();
    public DbSet<Category> Categories => _context.Set<Category>();
    public DbSet<Person> Persons => _context.Set<Person>();
    public DbSet<Family> Families => _context.Set<Family>();
    public DbSet<Child> Children => _context.Set<Child>();
}