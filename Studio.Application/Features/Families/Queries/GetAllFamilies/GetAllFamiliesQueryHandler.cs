namespace Studio.Application.Features.Families.Queries.GetAllFamilies;

public class GetAllFamiliesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetAllFamiliesQuery, List<GetAllFamiliesDto>>
{
    public async Task<List<GetAllFamiliesDto>> Handle(GetAllFamiliesQuery request, CancellationToken ct)
    {
        long familyId = request.FilterFamilyId ?? 0;
        var dbFamilies = await uow.ViewFamilies
            .Where(x => x.Active)
            .Where
            (x =>
                familyId == 0 &&
                (
                    x.Title.Contains(request.Search) ||
                    x.MotherMobile.Contains(request.Search) ||
                    x.FatherMobile.Contains(request.Search)
                ) || x.Id == familyId
            )
            .OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Title,
                x.FatherMobile,
                x.MotherMobile
            })
            .Take(10)
            .ToListAsync(ct);

        Func<string, string, string, string> getTitle = (title, fatherMobile, motherMobile) =>
        {
            bool isFatherMobileEmpty = false;
            if (string.IsNullOrEmpty(fatherMobile) || fatherMobile == "-")
            {
                isFatherMobileEmpty = true;
            }
            bool isMotherMobileEmpty = false;
            if (string.IsNullOrEmpty(motherMobile) || motherMobile == "-")
            {
                isMotherMobileEmpty = true;
            }

            if (isFatherMobileEmpty && isMotherMobileEmpty)
            {
                return title;
            }
            if (isMotherMobileEmpty && !isFatherMobileEmpty)
            {
                return $"{title}-{fatherMobile}";
            }
            if (!isMotherMobileEmpty && isFatherMobileEmpty)
            {
                return $"{title}-{motherMobile}";
            }

            return $"{title}-{fatherMobile}-{motherMobile}";
        };

        var families = dbFamilies
            .Select(x => new GetAllFamiliesDto
            {
                Id = x.Id,
                Title = getTitle(x.Title, x.FatherMobile, x.MotherMobile),
                FamilyTitle = x.Title
            }).ToList();

        return families;

    }
}
