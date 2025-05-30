namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public class UpdateTemplateCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateTemplateCommand, Result<int>>
{
    public async Task<Result<int>> Handle(UpdateTemplateCommand request, CancellationToken cancellationToken)
    {
        var tmp = await uow.NotificationTemplates.FindAsync(request.Id, cancellationToken);

        if (tmp == null)
        {
            return Result<int>.Failed("Template not found.");
        }
        tmp.Title = request.Title;
        tmp.TemplateText = request.NotificationTemplate;
        tmp.SendDaysToEvent = request.SendDaysToEvent;  
        tmp.SendToFather = request.SendToFather;
        tmp.SendToMother = request.SendToMother;
        tmp.Active = request.Active;

        uow.NotificationTemplates.Update(tmp);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<int>.Failed(result.Message);
        }
        return Result<int>.Ok(tmp.Id);
    }
}
