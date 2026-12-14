using Studio.Application.Dtos;

namespace Studio.Application.Features.Execution;

/// <summary>
/// One responsibility of a project time, in both directions. On write only the two ids count: titles and
/// <see cref="Locked"/> are ignored (the server decides them).
/// </summary>
public class ExecutionAssignmentDto
{
    public long RoleId { get; set; }
    public long PersonnelId { get; set; }
    public string RoleTitle { get; set; }
    public string PersonnelTitle { get; set; }
    public bool Locked { get; set; }
}

public class ExecutionCapability
{
    public bool Enabled { get; set; }
    public bool CanAssign { get; set; }
    public bool CanManageCatalog { get; set; }
    public bool CanManageEligibility { get; set; }
    public bool CanViewPerformance { get; set; }
    /// <summary>The server asks for and enforces performer confirmation on status changes.</summary>
    public bool TransitionConfirmationEnabled { get; set; }
    public List<string> Order { get; set; }
    public List<ExecutionRoleOption> Roles { get; set; }
    public ReservationCapability Reservation { get; set; }
}

public class ExecutionRoleOption
{
    public long Id { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public bool Required { get; set; }
    public bool Visible { get; set; }
    public List<long> ProjectTypeIds { get; set; }
    public List<ItemComboBoxDto> People { get; set; }
}

public class ReservationCapability
{
    public bool Enabled { get; set; }
    public bool CanAssign { get; set; }
    public List<ItemComboBoxDto> People { get; set; }
    public string SuggestedPersonnelTitle { get; set; }
}
