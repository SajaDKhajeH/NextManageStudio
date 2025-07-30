using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.BasicInfo.Commands.CreateSubItems
{
    public class CreateSubItemsCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateSubItemsCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(CreateSubItemsCommand request, CancellationToken cancellationToken)
        {
            var item = await uow.Items.Include(x => x.SubItems)
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

            if (item == null)
            {
                return Result<Guid>.Failed("آیتم با این شناسه یافت نشد!");
            }

            if (item.SubItems == null)
            {
                item.SubItems = new List<Item>();
            }

            foreach (var reqSubItem in request.SubItems)
            {
                Item subItem;
                if (reqSubItem.Id.HasValue)
                {
                    subItem = item.SubItems.Single(x => x.Id == reqSubItem.Id);
                }
                else
                {
                    if (reqSubItem.Active)
                        subItem = new Item();
                    else
                        continue;
                }

                subItem.Title = reqSubItem.Title;
                subItem.CategoryId = (short)Categories.NoCategory;
                subItem.Active = reqSubItem.Active;
                subItem.Priority = reqSubItem.Priority;

                if (!reqSubItem.Id.HasValue && subItem.Active)
                {
                    item.SubItems.Add(subItem);
                }
            }

            foreach (var deactiveSubItem in item.SubItems.Where(x => !x.Active))
            {
                if (!uow.ProjectCheckListItems.Any(x => x.ItemId == deactiveSubItem.Id))
                {
                    item.SubItems.Remove(deactiveSubItem);
                }
            }

            var res = await uow.SaveChangesAsync(cancellationToken);

            if (!res.Success)
                return res.Failed<Guid>();

            return Result<Guid>.Ok(item.Id);
        }
    }
}
