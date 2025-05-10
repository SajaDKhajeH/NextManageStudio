namespace Studio.Application.Features.Products.Queries.GetSetting
{
    public record GetSettingQuery(string Key) : IRequest<string>;
}