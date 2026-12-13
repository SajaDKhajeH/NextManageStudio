using Studio.Application.Dtos;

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

    public static async Task<List<ItemComboBoxDto>> ActiveAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        var users = await uow.Users.AsNoTracking().Where(x => x.Active)
            .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
            .Select(x => new { x.Id, x.FirstName, x.LastName }).ToListAsync(ct);
        return users.Select(x => new ItemComboBoxDto { Id = x.Id, Title = $"{x.FirstName} {x.LastName}".Trim() }).ToList();
    }

    /// <summary>Active, eligible personnel of every role.</summary>
    public static async Task<Dictionary<long, List<ItemComboBoxDto>>> EligibleByRoleAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        var people = await ActiveAsync(uow, ct);
        var rows = await uow.ExecutionRoleEligibilities.AsNoTracking()
            .Select(x => new { x.ExecutionRoleId, x.UserId }).ToListAsync(ct);
        return rows.GroupBy(x => x.ExecutionRoleId)
            .ToDictionary(g => g.Key, g => people.Where(p => g.Any(r => r.UserId == p.Id)).ToList());
    }
}
