namespace Studio.Application.Features.Families.Queries.GetFamilyInfoForTrackingModal;

public class GetFamilyInfoForTrackingModalQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetFamilyInfoForTrackingModalQuery, Result<FamilyInfoForTrackingDto>>
{
    public async Task<Result<FamilyInfoForTrackingDto>> Handle(GetFamilyInfoForTrackingModalQuery request, CancellationToken ct)
    {
        if (!long.TryParse(request.familyId, out var familyId) || familyId <= 0)
            return Result<FamilyInfoForTrackingDto>.Failed("شناسه خانواده معتبر نیست");

        var family = await uow.Families
            .Include(x => x.Father)
            .Include(x => x.Mother)
            .Include(x => x.Children)
            .Include(x => x.FamilyTags)
                .ThenInclude(ft => ft.Tag).ThenInclude(t => t.Group)
            .FirstOrDefaultAsync(x => x.Id == familyId, ct);

        if (family == null)
            return Result<FamilyInfoForTrackingDto>.Failed("خانواده یافت نشد");

        string acquaintanceTitle = null;
        if (family.DiscoveryMethodId.HasValue)
        {
            acquaintanceTitle = await uow.Items
                .Where(i => i.Id == family.DiscoveryMethodId.Value)
                .Select(i => i.Title)
                .FirstOrDefaultAsync(ct);
        }

        return Result<FamilyInfoForTrackingDto>.Ok(new FamilyInfoForTrackingDto
        {
            Title = family.Title,
            FatherFullName = family.Father == null ? "" : $"{family.Father.FirstName} {family.Father.LastName}",
            FatherPhone = family.Father?.Mobile ?? "",
            FatherBirthDate = family.Father?.BirthDate ?? "",
            MotherFullName = family.Mother == null ? "" : $"{family.Mother.FirstName} {family.Mother.LastName}",
            MotherPhone = family.Mother?.Mobile ?? "",
            MotherBirthDate = family.Mother?.BirthDate ?? "",
            ChildrenNames = family.Children == null || family.Children.Count == 0
                ? "—"
                : string.Join("، ", family.Children.Select(c => c.FirstName)),
            AcquaintanceMethod = acquaintanceTitle ?? "",
            CustomerTags = family.FamilyTags == null
                ? new List<CustomerTagForTrackingDto>()
                : family.FamilyTags
                    .Where(ft => ft.Tag != null)
                    .Select(ft => new CustomerTagForTrackingDto { Title = ft.Tag.Title, GroupTitle = ft.Tag.Group?.Title })
                    .ToList()
        });
    }
}
