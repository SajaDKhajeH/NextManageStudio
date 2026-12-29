using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;

namespace Studio.Application.Features.StaffPay;

/// <summary>Staff pay rows of the current studio, and one read of all the work pay is calculated from. Never saves.</summary>
public interface IStaffPayStore
{
    Task<StaffPaySettings> SettingsAsync(CancellationToken ct);
    /// <summary>Rules in use, every version. Removed ones are left out.</summary>
    Task<List<StaffPayRule>> RulesAsync(CancellationToken ct);
    Task<List<StaffPaySalaryRole>> SalaryRolesAsync(CancellationToken ct);
    Task<List<StaffPaySalary>> SalariesAsync(CancellationToken ct);
    Task<StaffPayManualAmount> ManualAmountAsync(StaffPayWork work, long sourceId, byte roleId, long userId, CancellationToken ct);
    /// <summary>Whether any studio has a rate, salary or typed amount for the role, removed ones included.</summary>
    Task<bool> IsRoleUsedInAnyStudioAsync(byte roleId, CancellationToken ct);
    void Add(object row);
    void Delete(StaffPaySalaryRole row);
    /// <summary>The work, projects and invoices from the start date on, with money in the studio's unit.</summary>
    Task<PayWorld> WorldAsync(StaffPaySettings settings, bool isToman, string today, CancellationToken ct);
}
