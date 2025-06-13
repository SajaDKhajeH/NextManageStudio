namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public class UpdateTemplateCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateTemplateCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateTemplateCommand request, CancellationToken cancellationToken)
    {
        var tmp = await uow.NotificationTemplates.FindAsync(request.Id, cancellationToken);

        if (tmp == null)
        {
            return Result<Guid>.Failed("Template not found.");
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
            return Result<Guid>.Failed(result.Message);
        }
        return Result<Guid>.Ok(tmp.Id);
    }
}
