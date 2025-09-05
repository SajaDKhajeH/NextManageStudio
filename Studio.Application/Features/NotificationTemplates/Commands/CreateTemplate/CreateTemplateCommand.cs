namespace Studio.Application.Features.NotificationTemplates.Commands.CreateTemplate;

public record CreateTemplateCommand(
string Title,
bool Active,
decimal? SalePrice,
decimal? BuyPrice,
int? InventoryCount,
int GroupId,
string Desc,
int Priority,
bool CheckInventory
) : IRequest<Result<long>>;
