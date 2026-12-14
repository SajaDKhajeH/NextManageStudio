using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Mappers;
using Studio.Domain.Enums;
using Studio.Domain.Repositories;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetProject;

public class GetProjectQueryHandler(
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo,
    ICurrentUserService currentUserService
) : IRequestHandler<GetProjectQuery, Result<GetProjectVM>>
{
    public async Task<Result<GetProjectVM>> Handle(GetProjectQuery request, CancellationToken ct)
    {
        var projectId = request.Id;
        var baseUrl = await settingRepo.GetBaseUrlAsync(ct);
        var p = await uow.Projects
            .Where(x => x.Id == projectId)
            .Include(x => x.Status)
            .Include(x => x.ProjectProjectTypes)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Albums).ThenInclude(a => a.Designer)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Albums).ThenInclude(a => a.Size)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Albums).ThenInclude(a => a.Type)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Equipments).ThenInclude(a => a.Equipment)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Staffs).ThenInclude(a => a.StaffUserRole).ThenInclude(u => u.User)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Photos).ThenInclude(a => a.Designer)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Videos).ThenInclude(a => a.Editor)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Location)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Hall)
            .Include(x => x.ProjectTimes).ThenInclude(t => t.Schedule)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);


        if (p == null)
        {
            return Result<GetProjectVM>.Failed("پروژه با این شناسه یافت نشد!");
        }

        var project = new GetProjectVM
        {
            Description = p.Description,
            AlbumDesignerStepId = p.AlbumDesignerStepId,
            DesignerStepId = p.DesignerStepId,
            EditorStepId = p.EditorStepId,
            StepKey = p.Status.StepKey,
            ProjectStatusId = p.StatusId,
            FamilyId = p.FamilyId,
            ProjectTypeIds = p.ProjectProjectTypes.Select(pt => pt.ProjectTypeId).ToList(),
            ProjectTitle = p.Title,
            ProjectCode = p.Code,
            IsForce = p.IsForce,
            ProjectTimes = p.ProjectTimes.Select(t => new ProjectTimeModel
            {
                Id = t.Id,
                // A cancelled or deleted appointment no longer owns its time.
                ScheduleId = t.Schedule != null && !t.Schedule.IsCanceled ? t.ScheduleId : null,
                IsScheduleLinked = t.Schedule != null && !t.Schedule.IsCanceled,
                Date = t.Date,
                Time = t.Time == null ? null : t.Time.Value.ToString(@"hh\:mm"),
                Duration = t.Duration,
                Location = t.Location.ToCombo(),
                Hall = t.Hall.ToCombo(),
                EquipmentsActive = t.EquipmentsActive,
                Equipments = t.Equipments
                    .Select(m => new ProjectEquipmentModel
                    {
                        Id = m.Id,
                        Desc = m.Description,
                        Cost = m.Cost.Amount,
                        Equipment = m.Equipment.ToCombo()
                    }).ToList(),
                StaffsActive = t.StaffsActive,
                Team = t.Staffs
                    .Select(bn => new ProjectBeneficiaryModel
                    {
                        Id = bn.Id,
                        Fee = bn.Fee.Amount,
                        Beneficiary = new ItemComboBoxDto
                        {
                            Id = uow.UserRoles.FirstOrDefault(y => y.Id == bn.StaffUserRoleId).UserId,
                            Title = $"{bn.StaffUserRole.User.FirstName} {bn.StaffUserRole.User.LastName}"
                        },
                        Role = new ItemComboBoxDto
                        {
                            Id = uow.UserRoles.FirstOrDefault(y => y.Id == bn.StaffUserRoleId).RoleId,
                            Title = $"{bn.StaffUserRole.User.FirstName} {bn.StaffUserRole.User.LastName}"
                        },
                    }).ToList(),
                PhotosActive = t.PhotosActive,
                Photos = t.Photos.Select(p => p.ToDto()).ToList(),
                VideosActive = t.VideosActive,
                Videos = t.Videos.Select(v => v.ToDto()).ToList(),
                AlbumActive = t.AlbumActive,
                Albums = t.Albums.Select(v => v.ToDto()).ToList(),
            }).ToList(),
        };


        if (await Features.Execution.ExecutionCapabilities.IsEnabledAsync(uow, p.TenantId, ct))
        {
            var executions = await Features.Execution.ExecutionAssignments.ReadAsync(
                uow, project.ProjectTimes.Select(x => x.Id.Value).ToList(), ct);
            project.ProjectTimes.ForEach(x => x.ExecutionAssignments = executions[x.Id.Value]);
        }

        var lastSchedule = await uow.Schedules
            .Where(x => x.ProjectId != null && x.ProjectId == projectId)
            .OrderByDescending(x => x.MiladiDate)
            .Select(x => new
            {
                x.Date,
                Time = x.Time == null ? "" : x.Time.Value.ToTime()
            }).FirstOrDefaultAsync(ct);

        if (lastSchedule != null)
        {
            project.LastScheduleDate = lastSchedule.Date;
            project.LastScheduleTime = lastSchedule.Time;
        }

        var lastPayment = await uow.Transactions
            .Where(x => x.ProjectId != null && x.ProjectId == projectId)
            .Where(x => x.BesPrice > 0)
            .OrderByDescending(x => x.MiladiDate)
            .Select(x => new
            {
                DateTime = x.MiladiDate.ToShamsiWithTime(),
                Amount = x.BesPrice
            }).FirstOrDefaultAsync(ct);

        if (lastPayment != null)
        {
            project.LastPayDateTime = lastPayment.DateTime;
            project.LastPayAmount = lastPayment.Amount;
        }

        #region CheckPermission

        if (currentUserService.Role != Domain.Enums.Roles.Admin)
        {
            //TODO:: javad goft felan dastresie monshi check nashe
            //var userRoleId = currentUserService.UserRoleId;
            //var ptojectTypesHasAccess = await uow.DataPermissions
            //    .AsNoTracking()
            //    .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
            //    .Select(x => new { x.RowId, x.CanView })
            //    .ToListAsync(ct);


            //var projectTypeAccess = ptojectTypesHasAccess
            //    .First(x => p.ProjectProjectTypes.Any(y => y.ProjectTypeId == x.RowId));

            //if (!projectTypeAccess.CanView)
            //{
            //    return Result<GetProjectVM>.Failed("شما مجوز مشاهده این نوع پروژه را ندارد!");
            //}
        }

        #endregion

        #region ProjectRules

        // APP-102: projects have several types since the multi-type refactor — ProjectTypeId was never filled, so the
        // rules section was dead. The rule is the first active type (by priority) that has rules text.
        var projectTypeIds = project.ProjectTypeIds ?? [];
        var projectTypeRule = await uow.Items
            .Where(x => projectTypeIds.Contains(x.Id))
            .Where(x => x.Active && x.Desc != null && x.Desc != "")
            .OrderBy(x => x.Priority)
            .Select(x => new
            {
                x.Id,
                x.NotificationTemplateId,
                x.Desc
            }).FirstOrDefaultAsync(ct);
        project.ProjectTypeId = projectTypeRule?.Id ?? projectTypeIds.FirstOrDefault();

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
                    // APP-102: the rules SMS, not any successful SMS of the project.
                    var sentRuleNotification = await Specifications.ProjectSpecifications.RulesSmsNotifications(uow, request.Id)
                        .OrderByDescending(x => x.SendAt)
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

        #region Show Steps Buttons
        // APP-102: the assigned workers come from the active parts of the times (these ids were never filled, so no
        // steps button was ever shown).
        project.DesignerId = p.ProjectTimes.Where(t => t.PhotosActive).SelectMany(t => t.Photos)
            .Select(x => x.DesignerId).FirstOrDefault(x => x != null);
        project.EditorId = p.ProjectTimes.Where(t => t.VideosActive).SelectMany(t => t.Videos)
            .Select(x => x.EditorId).FirstOrDefault(x => x != null);
        project.AlbumDesignerId = p.ProjectTimes.Where(t => t.AlbumActive).SelectMany(t => t.Albums)
            .Select(x => x.DesignerId).FirstOrDefault(x => x != null);
        project.ScheduleId = p.ProjectTimes.OrderBy(t => t.Date).Select(t => t.ScheduleId).FirstOrDefault(x => x != null);
        project.TagIds = await uow.ProjectTags.Where(x => x.ProjectId == p.Id).Select(x => x.TagId).ToListAsync(ct);

        if ((project.DesignerId ?? 0) > 0)
        {
            //project.StatusIdForChangeWorkerStep = await uow.ProjectStatuses
            //        .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            //        .Select(x => x.Id)
            //        .FirstOrDefaultAsync(ct);
            if (project.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            {
                project.ShowDesignerSteps = true;
            }
        }

        if ((project.EditorId ?? 0) > 0)
        {
            //if ((project.StatusIdForChangeWorkerStep ?? 0) <= 0)
            //{
            //    project.StatusIdForChangeWorkerStep = await uow.ProjectStatuses
            //            .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            //            .Select(x => x.Id)
            //            .FirstOrDefaultAsync(ct);
            //}
            if (project.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            {
                project.ShowEditorSteps = true;
            }
        }

        if ((project.AlbumDesignerId ?? 0) > 0)
        {
            //project.StatusIdForChangeAlbumStep = await uow.ProjectStatuses
            //        .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForAlbum)
            //        .Select(x => x.Id)
            //        .FirstOrDefaultAsync(ct);
            if (project.StepKey == Domain.Enums.ProjectStatuses.ReadyForAlbum)
            {
                project.ShowAlbumDesignerSteps = true;
            }
        }
        #endregion

        project.CustomerDebitBalance = await uow.Transactions
            .Where(x => x.FamilyId == project.FamilyId)
            .SumAsync(y => y.BedPrice - y.BesPrice);

        return Result<GetProjectVM>.Ok(project);


    }
}
