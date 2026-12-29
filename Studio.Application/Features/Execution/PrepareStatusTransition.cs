using Studio.Application.Dtos;

namespace Studio.Application.Features.Execution;

public class TransitionSlotDto
{
    public long ProjectTimeId { get; set; }
    public long RoleId { get; set; }
    public string ActivityKey { get; set; }
    public string TimeTitle { get; set; }
    public string RoleTitle { get; set; }
    public bool Required { get; set; }
    public bool Completed { get; set; }
    public string AssignedTitle { get; set; }
    public List<ItemComboBoxDto> People { get; set; }
}

public record PrepareStatusTransitionDto(string TransitionToken, List<TransitionSlotDto> Slots);

/// <summary>
/// A status change no longer asks who did the work. Kept only for pages opened before that release, which call this
/// first and go straight on to <c>/Project/ChangeStatus</c> when there is nothing to confirm.
/// </summary>
public record PrepareStatusTransitionCommand(long ProjectId, long TargetStatusId) : IRequest<Result<PrepareStatusTransitionDto>>;

public class PrepareStatusTransitionCommandHandler : IRequestHandler<PrepareStatusTransitionCommand, Result<PrepareStatusTransitionDto>>
{
    public Task<Result<PrepareStatusTransitionDto>> Handle(PrepareStatusTransitionCommand request, CancellationToken ct)
        => Task.FromResult(Result<PrepareStatusTransitionDto>.Ok(new PrepareStatusTransitionDto("none", [])));
}
