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
        var customerId = currentUserService.UserId;
        if (customerId == 0)
            return Result.Unauthorized("کاربر احراز هویت نشده است");

        // SEC-P02: the project must belong to the caller's own family (father or mother). Same answer as a missing
        // project, so project ids cannot be probed.
        var owner = await uow.Projects
            .Where(p => p.Id == request.ProjectId
                        && (p.Family.FatherId == customerId || p.Family.MotherId == customerId))
            .Select(p => new
            {
                p.Family.RequireSettlementForMediaApproval,
                Debit = p.Family.Transactions.Sum(t => (decimal?)(t.BedPrice - t.BesPrice)) ?? 0
            })
            .FirstOrDefaultAsync(ct);
        if (owner == null)
            return Result.NotFound("پروژه یافت نشد");

        // Same rule as GetCustomerProjects: media of a family that must settle first cannot be reviewed while in debt.
        if (owner.RequireSettlementForMediaApproval && owner.Debit > 0)
            return Result.Forbidden("پیش از بررسی تصاویر، لطفاً بدهی خود را تسویه کنید");

        // Get all project files for validation (duplicates are rejected by the validator)
        var projectFileIds = request.Approved.Concat(request.Rejected.Select(r => r.Id)).Distinct().ToList();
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
