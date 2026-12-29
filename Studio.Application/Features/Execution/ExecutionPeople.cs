namespace Studio.Application.Features.Execution;

/// <summary>Personnel = the tenant's <c>User</c> rows. A person does not have to sign in to be chosen here.</summary>
public static class ExecutionPeople
{
    public static async Task<Dictionary<long, string>> NamesAsync(IStudioUnitOfWork uow, IEnumerable<long> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
            return [];
        var users = await uow.Users.AsNoTracking().Where(x => list.Contains(x.Id))
            .Select(x => new { x.Id, x.FirstName, x.LastName }).ToListAsync(ct);
        return users.ToDictionary(x => x.Id, x => $"{x.FirstName} {x.LastName}".Trim());
    }
}
