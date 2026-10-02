using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Settings.Commands.SetSetting;

public record SetSettingCommand(string Key, string Value) : IRequest<Result>;

public class SetSettingCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService
) : IRequestHandler<SetSettingCommand, Result>
{
    public async Task<Result> Handle(SetSettingCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;

        var setting = await uow.Settings
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == request.Key, ct);

        if (setting == null)
        {
            uow.Settings.Add(new Setting
            {
                TenantId = tenantId,
                Key = request.Key,
                Value = request.Value
            });
        }
        else
        {
            setting.Value = request.Value;
        }

        return await uow.SaveChangesAsync(ct);
    }
}
