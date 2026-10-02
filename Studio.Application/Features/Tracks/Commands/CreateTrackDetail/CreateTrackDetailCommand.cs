namespace Studio.Application.Features.Tracks.Commands.CreateTrackDetail;

public record CreateTrackDetailCommand(
    long trackId,
    long trackDetailId,
    long detailId,
    string td_Desc,
    string td_Date,
    string td_Time,
    string td_NextDate,
    string td_NextTime,
    string td_nextResponsible) : IRequest<Result>;
