namespace Studio.Application.Features.BasicInfo.Commands.UpdateItemDesc;

public record UpdateItemDescCommand(long Id, string Desc) : IRequest<Result>;