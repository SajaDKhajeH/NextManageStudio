using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.BasicInfo.Commands.CreateSubItems
{
    public class CreateSubItemsCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateSubItemsCommand, Result<long>>
    {
        public async Task<Result<long>> Handle(CreateSubItemsCommand request, CancellationToken cancellationToken)
        {
            var item = await uow.Items.Include(x => x.SubItems)
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

            if (item == null)
            {
                return Result<long>.Failed("آیتم با این شناسه یافت نشد!");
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

            // Remove deactivated sub-items no project check list refers to. Materialize first: removing from
            // item.SubItems while enumerating a lazy Where over it threw "Collection was modified".
            var deactivated = item.SubItems.Where(x => !x.Active).ToList();
            var deactivatedIds = deactivated.Select(x => x.Id).ToList();
            var usedIds = (await uow.ProjectCheckListItems
                    .Where(x => deactivatedIds.Contains(x.ItemId))
                    .Select(x => x.ItemId)
                    .Distinct()
                    .ToListAsync(cancellationToken))
                .ToHashSet();

            foreach (var deactiveSubItem in deactivated.Where(x => !usedIds.Contains(x.Id)))
            {
                item.SubItems.Remove(deactiveSubItem);
            }

            var res = await uow.SaveChangesAsync(cancellationToken);

            if (!res.Success)
                return res.Failed<long>();

            return Result<long>.Ok(item.Id);
        }
    }
}
