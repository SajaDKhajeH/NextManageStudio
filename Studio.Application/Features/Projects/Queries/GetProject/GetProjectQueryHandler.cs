using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Dtos;
using Studio.Domain.Enums;
using Studio.Domain.Repositories;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetProject;

public class GetProjectQueryHandler(
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo,
    ICurrentUserService currentUserService
) : IRequestHandler<GetProjectQuery, Result<CreateProjectCommand>>
{
    public async Task<Result<CreateProjectCommand>> Handle(GetProjectQuery request, CancellationToken ct)
    {
        var baseUrl = await settingRepo.GetBaseUrlAsync(ct);
        var project = await uow.Projects
            .Where(x => x.Id == request.Id)
            .Select(x => new CreateProjectCommand
            {
                FamilyId = x.FamilyId,
                ProjectTypeId = x.ProjectTypeId,
                ProjectTitle = x.Title,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                IsForce = x.IsForce,
                DesignerId = x.DesignerId,
                PhotoBaseDir = x.PicturesDirectory,
                EditorId = x.EditorId,
                VideoBaseDir = x.VideosDirectory,
                Locations = x.ProjectExpenses.Where(x => x.ProjectExpenseType == ProjectExpenseTypes.Location)
                    .Select(x => new ProjectLocationModel
                    {
                        Id = x.Id,
                        Desc = x.Description,
                        Expense = x.Price,
                        Location = new ItemComboBoxDto { Id = x.ItemId, Title = x.Title }
                    }).ToList(),
                Materials = x.ProjectExpenses.Where(x => x.ProjectExpenseType == ProjectExpenseTypes.Material)
                    .Select(x => new ProjectMaterialModel
                    {
                        Id = x.Id,
                        Desc = x.Description,
                        Expense = x.Price,
                        Material = new ItemComboBoxDto { Id = x.ItemId, Title = x.Title }
                    }).ToList(),
                Beneficiaries = x.ProjectExpenses.Where(x => x.ProjectExpenseType == ProjectExpenseTypes.Beneficiary)
                    .Select(x => new ProjectBeneficiaryModel
                    {
                        Id = x.Id,
                        Desc = x.Description,
                        Expense = x.Price,
                        Beneficiary = new ItemComboBoxDto { Id = x.ItemId, Title = x.Title }
                    }).ToList(),
                Photos = x.ProjectFiles.Where(x => x.ProjectFileType == ProjectFileTypes.Picture)
                    .Select(x => new ProjectFileItemModel
                    {
                        Id = x.Id,
                        Desc = x.Description,
                        Code = x.Title,
                        FileId = x.FileId,
                        Url = x.File == null || string.IsNullOrEmpty(baseUrl) ? "" : $"{baseUrl}{x.File.Path}",
                        FileTitle = x.File == null ? "" : x.File.Title,
                        Worker = new ItemComboBoxDto
                        {
                            Id = x.WorkerId ?? 0,
                            Title = $"{x.Worker.FirstName} {x.Worker.LastName}"
                        }
                    }).ToList(),
                Videos = x.ProjectFiles.Where(x => x.ProjectFileType == ProjectFileTypes.Video)
                    .Select(x => new ProjectFileItemModel
                    {
                        Id = x.Id,
                        Desc = x.Description,
                        Code = x.Title,
                        Worker = new ItemComboBoxDto
                        {
                            Id = x.WorkerId ?? 0,
                            Title = $"{x.Worker.FirstName} {x.Worker.LastName}"
                        }
                    }).ToList(),
                CheckList = x.CheckLists.Select(x => new ProjectCheckListDto
                {
                    Title = x.Title,
                    DoneBy = x.DoneBy == null ? "-" : $"{x.DoneBy.FirstName} {x.DoneBy.LastName}",
                    IsDone = x.IsDone,
                    DoneTime = x.DoneTime == null ? "-" : x.DoneTime.Value.ToShamsiWithTime(),
                    ItemId = x.ItemId,
                    Priority = x.Priority
                }).ToList(),
                ContractDate = x.ContractDate,
                HasContract = x.HasContract,
                ContractUrl = x.ContractFileUrl
            }).FirstOrDefaultAsync(ct);
        if (project == null)
        {
            return Result<CreateProjectCommand>.Failed("پروژه با این شناسه یافت نشد!");
        }

        #region CheckPermission

        if (currentUserService.Role != Domain.Enums.Roles.Admin)
        {
            var userRoleId = currentUserService.UserRoleId;
            var ptojectTypesHasAccess = await uow.DataPermissions
                .AsNoTracking()
                .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
                .Select(x => new { x.RowId, x.CanView })
                .ToListAsync(ct);

            var projectTypeAccess = ptojectTypesHasAccess
                .Single(x => x.RowId == project.ProjectTypeId);

            if (!projectTypeAccess.CanView)
            {
                return Result<CreateProjectCommand>.Failed("شما مجوز مشاهده این نوع پروژه را ندارد!");
            }
        }

        #endregion

        #region ProjectRules

        var projectTypeRule = await uow.Items
            .Where(x => x.Id == project.ProjectTypeId)
            .Where(x => x.Active)
            .Select(x => new
            {
                x.Id,
                x.NotificationTemplateId,
                x.Desc
            }).SingleOrDefaultAsync(ct);

        project.HasRule = !string.IsNullOrEmpty(projectTypeRule?.Desc);

        if (project.HasRule)
        {
            if (projectTypeRule?.NotificationTemplateId != null)
            {
                var ruleNotifTemp = await uow.NotificationTemplates
                    .Where(x => x.Id == projectTypeRule.NotificationTemplateId && x.Active)
                    .SingleOrDefaultAsync(ct);

                if (ruleNotifTemp != null)
                {
                    project.RulesNotifText = ruleNotifTemp.TemplateText;
                    project.RulesNotifKeywords = ruleNotifTemp.Keywords;
                    var sentRuleNotification = await uow.Notifications
                        .Where(x => x.ProjectId == request.Id && x.SentTime != null && x.FailedTime == null)
                        .Select(x => new { x.SendAt, x.CreatedBy })
                        .FirstOrDefaultAsync(ct);

                    if (sentRuleNotification != null)
                    {
                        project.RulesNotifSendBy =
                            sentRuleNotification.CreatedBy.FirstName + " " + sentRuleNotification.CreatedBy.LastName;
                        project.RulesNotifSendTime = sentRuleNotification.SendAt.ToShamsiWithTime();
                    }

                    var acceptedRule = await uow.ProjectAcceptedRules
                        .Where(x => x.ProjectId == request.Id)
                        .Select(x => new
                        {
                            x.Id,
                            x.CreationTime,
                            x.Customer,
                        }).OrderByDescending(x => x.CreationTime)
                        .FirstOrDefaultAsync(ct);

                    if (acceptedRule != null)
                    {
                        project.RulesAgreedTime = acceptedRule.CreationTime.ToShamsiWithTime();
                        project.RulesAgreedBy = acceptedRule.Customer.FirstName + " " + acceptedRule.Customer.LastName;

                        if (string.IsNullOrWhiteSpace(project.RulesAgreedBy))
                        {
                            var otherAcceptedRule = await uow.ProjectAcceptedRules
                                .Where(x => x.ProjectId == request.Id && x.Id != acceptedRule.Id)
                                .Select(x => new
                                {
                                    x.Id,
                                    x.CreationTime,
                                    x.Customer,
                                }).OrderByDescending(x => x.CreationTime)
                                .FirstOrDefaultAsync(ct);
                            if (otherAcceptedRule != null)
                            {
                                project.RulesAgreedTime = otherAcceptedRule.CreationTime.ToShamsiWithTime();
                                project.RulesAgreedBy = otherAcceptedRule.Customer.FirstName + " " + otherAcceptedRule.Customer.LastName;
                            }
                            if (string.IsNullOrWhiteSpace(project.RulesAgreedBy))
                            {
                                if (acceptedRule.Customer.Gender == Gender.Male)
                                {
                                    project.RulesAgreedBy = await uow.Families
                                        .Where(x => x.FatherId == acceptedRule.Customer.Id)
                                        .Select(x => x.Title)
                                        .FirstOrDefaultAsync(ct);
                                }
                                else if (acceptedRule.Customer.Gender == Gender.Female)
                                {
                                    project.RulesAgreedBy = await uow.Families
                                        .Where(x => x.MotherId == acceptedRule.Customer.Id)
                                        .Select(x => x.Title)
                                        .FirstOrDefaultAsync(ct);
                                }
                                else
                                {
                                    project.RulesAgreedBy = "";
                                }
                            }
                        }
                    }
                }
            }
        }

        #endregion

        return Result<CreateProjectCommand>.Ok(project);
    }
}