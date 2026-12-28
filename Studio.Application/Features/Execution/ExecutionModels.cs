using Studio.Application.Dtos;

namespace Studio.Application.Features.Execution;

/// <summary>The <c>executionTeamV1</c> object of <c>/Setting/FormDefaults</c>; today only the appointment form reads it.</summary>
public class ExecutionCapability
{
    /// <summary>Always false: execution roles are retired. Pages opened before that release switch their columns off by it.</summary>
    public bool Enabled { get; set; }
    public ReservationCapability Reservation { get; set; }
}

public class ReservationCapability
{
    public bool Enabled { get; set; }
    public bool CanAssign { get; set; }
    public List<ItemComboBoxDto> People { get; set; }
    public string SuggestedPersonnelTitle { get; set; }
}
