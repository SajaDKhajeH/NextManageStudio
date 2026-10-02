using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.SaveCustomerReactions;

public class SaveCustomerReactionsCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService)
    : IRequestHandler<SaveCustomerReactionsCommand, Result>
{
    public async Task<Result> Handle(SaveCustomerReactionsCommand request, CancellationToken ct)
    {
        // Validate project exists
        var project = await uow.Projects
            .Where(p => p.Id == request.ProjectId)
            .FirstOrDefaultAsync(ct);

        if (project == null)
            return Result.Failed("پروژه یافت نشد");

        // Get current user (customer)
        var customerId = currentUserService.UserId;
        if (customerId == 0)
            return Result.Failed("کاربر احراز هویت نشده است");

        // Verify customer is associated with the project family
        var person = await uow.Persons
            .Where(p => p.Id == customerId)
            .FirstOrDefaultAsync(ct);

        if (person == null)
            return Result.Failed("اطلاعات مشتری یافت نشد");

        // Get all project files for validation
        var projectFileIds = request.Approved.Concat(request.Rejected.Select(r => r.Id)).ToList();
        var projectPhotos = await uow.ProjectPhotos
            .Where(pf => pf.ProjectTime.ProjectId == request.ProjectId && projectFileIds.Contains(pf.Id))
            .ToListAsync(ct);

        if (projectPhotos.Count != projectFileIds.Count)
            return Result.Failed("برخی از فایل‌ها یافت نشد");

        // Delete existing reactions for this project and customer (allow re-submission)
        var existingReactions = await uow.CustomerFileReactions
            .Where(r => r.ProjectId == request.ProjectId && r.CustomerId == customerId)
            .ToListAsync(ct);

        foreach (var reaction in existingReactions)
        {
            reaction.Deleted = true;
            reaction.DeletedById = customerId;
            reaction.DeletedTime = DateTime.Now;
        }

        var reactionTime = DateTime.Now;

        // Create approved reactions
        foreach (var photoId in request.Approved)
        {
            var reaction = new CustomerFileReaction
            {
                ProjectId = request.ProjectId,
                ProjectPhotoId = photoId,
                CustomerId = customerId,
                IsApproved = true,
                RejectionReason = null,
                OverallNote = request.OverallNote,
                ReactionTime = reactionTime,
                TenantId = person.TenantId,
                CreationTime = reactionTime,
                CreatedById = customerId
            };
            uow.CustomerFileReactions.Add(reaction);
        }

        // Create rejected reactions
        foreach (var rejectedFile in request.Rejected)
        {
            var reaction = new CustomerFileReaction
            {
                ProjectId = request.ProjectId,
                ProjectPhotoId = rejectedFile.Id,
                CustomerId = customerId,
                IsApproved = false,
                RejectionReason = rejectedFile.Reason,
                OverallNote = request.OverallNote,
                ReactionTime = reactionTime,
                TenantId = person.TenantId,
                CreationTime = reactionTime,
                CreatedById = customerId
            };
            uow.CustomerFileReactions.Add(reaction);
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}
