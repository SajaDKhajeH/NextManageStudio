namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplateText;

public class UpdateTemplateTextCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UpdateTemplateTextCommand, Result>
{
    public async Task<Result> Handle(UpdateTemplateTextCommand request, CancellationToken ct)
    {
        var item = await uow.NotificationTemplates
            .SingleOrDefaultAsync(x => x.Id == request.Id, ct);
        
        if (item == null)
        {
            return Result.Failed("شناسه ارسالی یافت نشد!");
        }

        item.TemplateText = request.Text;

        var res = await uow.SaveChangesAsync(ct);

        return res;
    }
}