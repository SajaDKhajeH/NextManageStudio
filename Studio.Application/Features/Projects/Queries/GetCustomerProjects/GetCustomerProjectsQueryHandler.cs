using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Domain.Repositories;

namespace Studio.Application.Features.Projects.Queries.GetCustomerProjects;

public class GetCustomerProjectsQueryHandler(
    ICurrentUserService currentUserService,
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo
) : IRequestHandler<GetCustomerProjectsQuery, Result<CustomerPanelViewModel>>
{
    public async Task<Result<CustomerPanelViewModel>> Handle(GetCustomerProjectsQuery request, CancellationToken ct)
    {
        var customerId = currentUserService.UserId;
        var family = await uow.Families
            .AsNoTracking()
            .Include(x => x.Transactions)
            .Where(x => (x.FatherId ?? 0) == customerId || (x.MotherId ?? 0) == customerId)
            .FirstOrDefaultAsync(ct);

        if (family == null)
        {
            return Result<CustomerPanelViewModel>.Failed("اطلاعات مشتری یافت نشد!");
        }


        var panelInfo = new CustomerPanelViewModel
        {
            DebitPrice = family.Transactions.Sum(x => x.BedPrice - x.BesPrice)
        };
        panelInfo.DebitPrice = Math.Max(0, panelInfo.DebitPrice);
        string baseUrl = await settingRepo.GetBaseUrlAsync(ct);

        var projects = await uow.Projects
             .AsNoTracking()
             .Where(x => x.FamilyId == family.Id)
             .Select(x => new GetCustomerProjectDto
             {
                 Id = x.Id,
                 Title = x.Title,
                 DeliverDate = "-",//TODO: javad fekr kone bege chikar konim
                 StatusTitle = x.Status == null ? "" : x.Status.Title,
                 StatusColor = x.Status.Color,
             }).ToListAsync(ct);

        // Customer visibility is independent of the approval debt gate: customers may review their gallery,
        // while SaveCustomerReactions enforces the gate server-side before accepting any decision.
        var projectIds = projects.Select(x => x.Id).ToList();
        if (projectIds.Count > 0)
        {
            var photos = await uow.ProjectPhotos.AsNoTracking()
                .Where(photo => projectIds.Contains(photo.ProjectTime.ProjectId)
                                && photo.ProjectTime.PhotosActive
                                && photo.SheetUrl != null && photo.SheetUrl != "")
                .Select(photo => new
                {
                    ProjectId = photo.ProjectTime.ProjectId,
                    Photo = new GetCustomerFileDto
                    {
                        Id = photo.Id,
                        Title = photo.Codes == null ? "" : string.Join(",", photo.Codes),
                        Codes = photo.Codes == null ? "" : string.Join(",", photo.Codes),
                        Url = photo.SheetUrl.StartsWith("http") ? photo.SheetUrl : baseUrl + photo.SheetUrl,
                        HasFeedback = uow.CustomerFileReactions.Any(reaction => reaction.ProjectId == photo.ProjectTime.ProjectId
                            && reaction.ProjectPhotoId == photo.Id && reaction.CustomerId == customerId && !reaction.Deleted),
                        IsApproved = uow.CustomerFileReactions.Where(reaction => reaction.ProjectId == photo.ProjectTime.ProjectId
                                && reaction.ProjectPhotoId == photo.Id && reaction.CustomerId == customerId && !reaction.Deleted)
                            .OrderByDescending(reaction => reaction.ReactionTime).Select(reaction => (bool?)reaction.IsApproved).FirstOrDefault() ?? false,
                        RejectionReason = uow.CustomerFileReactions.Where(reaction => reaction.ProjectId == photo.ProjectTime.ProjectId
                                && reaction.ProjectPhotoId == photo.Id && reaction.CustomerId == customerId && !reaction.Deleted)
                            .OrderByDescending(reaction => reaction.ReactionTime).Select(reaction => reaction.RejectionReason).FirstOrDefault()
                    }
                }).ToListAsync(ct);

            var photosByProject = photos.GroupBy(x => x.ProjectId).ToDictionary(x => x.Key, x => x.Select(y => y.Photo).ToList());
            foreach (var project in projects)
                if (photosByProject.TryGetValue(project.Id, out var projectPhotos))
                    project.Pictures = projectPhotos;
        }

        panelInfo.Projects = projects;
        return Result<CustomerPanelViewModel>.Ok(panelInfo);
    }
}
