using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Tenants.SeedData;

public class TenantCreatedSeedData(IStudioUnitOfWork _uow, Common.Interfaces.IPasswordHasher _passwordHasher, int tenantId)
{
    /// <summary>Initial password for seeded tenant accounts (stored hashed). Must be changed after first login.</summary>
    private const string InitialPassword = "1";

    private readonly DateTime _creationTime = DateTime.Now;
    private readonly long _creationBy = Constants.SeedConstants.AdminId;

    public async Task InsertAllAsync(CancellationToken cancellationToken)
    {
        #region Users

        var admin = InsertAdmin();
        var secretary = GetSecretary();
        _uow.Users.Add(admin);
        _uow.Users.Add(secretary);

        #endregion

        #region Settings

        _uow.Settings.AddRange(GetSettings());

        #endregion

        #region Items

        #region PayTypes

        List<Item> basicDatas = new();
        var payTypes = GetPayTypes();
        for (int i = 0; i < payTypes.Length; i++)
        {
            payTypes[i].Priority = (short)(i + 1);
            payTypes[i].CategoryId = ((short)Domain.Enums.Categories.PayType);
        }

        basicDatas.AddRange(payTypes);

        #endregion

        #region ExpenseTypes

        var expenseTypes = GetExpenseTypes();
        for (int i = 0; i < expenseTypes.Length; i++)
        {
            expenseTypes[i].Priority = (short)(i + 1);
            expenseTypes[i].CategoryId = ((short)Domain.Enums.Categories.ExpenseType);
        }

        basicDatas.AddRange(expenseTypes);

        #endregion

        #region ProjectTypes

        var projectTypes = GetProjectTypes();
        for (int i = 0; i < projectTypes.Length; i++)
        {
            projectTypes[i].Priority = (short)(i + 1);
            projectTypes[i].CategoryId = ((short)Domain.Enums.Categories.ProjectType);
        }

        basicDatas.AddRange(projectTypes);

        #endregion

        #region ProductGroups

        var productGroups = GetProductGroups();
        for (int i = 0; i < productGroups.Length; i++)
        {
            productGroups[i].Priority = (short)(i + 1);
            productGroups[i].CategoryId = ((short)Domain.Enums.Categories.ProductGroup);
        }

        basicDatas.AddRange(productGroups);

        #endregion

        #region DesignerSteps

        var designerSteps = GetDesignerSteps();
        for (int i = 0; i < designerSteps.Length; i++)
        {
            designerSteps[i].Priority = (short)(i + 1);
            designerSteps[i].CategoryId = ((short)Domain.Enums.Categories.DesignerSteps);
        }

        basicDatas.AddRange(designerSteps);

        #endregion

        #region EditorSteps

        var editorSteps = GetEditorSteps();
        for (int i = 0; i < editorSteps.Length; i++)
        {
            editorSteps[i].Priority = (short)(i + 1);
            editorSteps[i].CategoryId = ((short)Domain.Enums.Categories.EditorSteps);
        }

        basicDatas.AddRange(editorSteps);

        #endregion

        foreach (var item in basicDatas)
        {
            item.Active = true;
            item.TenantId = tenantId;
            item.CreatedById = _creationBy;
            item.CreationTime = _creationTime;
        }

        _uow.Items.AddRange(basicDatas);

        #endregion

        #region NotificationTemplates

        var notificationTemplateSeed = new
                NotificationTemplateTenantSeed(tenantId, _creationBy, _creationTime)
            .GetNotificationTemplates();
        _uow.NotificationTemplates.AddRange(notificationTemplateSeed);

        #endregion

        #region ProjectStatus

        _uow.ProjectStatuses.AddRange(GetProjectStatuses());

        #endregion

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await _uow.SaveChangesAsync(cancellationToken);
            if (!result.Success)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new Exception("Seeding failed:" + result.Message);
            }

            result = await SetProjectTypeDefaultNotificationTemplateAsync(cancellationToken);
            if (!result.Success)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new Exception("Seeding failed:" + result.Message);
            }

            result = await _uow.SaveChangesAsync(cancellationToken);

            if (!result.Success)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new Exception("Seeding failed:" + result.Message);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new Exception("Seeding failed catch:" + ex.Message);
        }
    }

    private async Task<Result> SetProjectTypeDefaultNotificationTemplateAsync(CancellationToken cancellationToken)
    {
        var projectTypes = await _uow.Items
            .Where(x => x.TenantId == tenantId)
            .Where(x => x.CategoryId == (short)Domain.Enums.Categories.ProjectType)
            .ToListAsync(cancellationToken);

        foreach (var projectType in projectTypes)
        {
            var template = await _uow.NotificationTemplates
                .Where(x => x.Key == ProjectRules.ProjectRulesKey && x.IsBaseTemplate)
                .SingleAsync(cancellationToken);

            var notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({projectType.Title})";
            _uow.NotificationTemplates.Add(notification);
            var res = await _uow.SaveChangesAsync(cancellationToken);

            if (res.Success)
            {
                projectType.NotificationTemplateId = notification.Id;
            }
            else
            {
                return res;
            }
        }

        return Result.Ok();
    }

    #region Users

    private User InsertAdmin()
    {
        var admin = new User
        {
            FirstName = "مدیر",
            LastName = "سیستم",
            Active = true,
            UserName = "admin",
            Password = _passwordHasher.Hash(InitialPassword),
            Gender = Domain.Enums.Gender.Male,
            CreatedById = _creationBy,
            TenantId = tenantId,
            CreationTime = _creationTime
        };
        admin.UserRoles =
        [
            new UserRole
            {
                RoleId = (byte)Domain.Enums.Roles.Admin,
                CreatedById = _creationBy,
                TenantId = tenantId,
                CreationTime = _creationTime,
                Active = true
            },
        ];
        return admin;
    }

    private User GetSecretary()
    {
        var sec = new User
        {
            FirstName = "منشی",
            LastName = "سیستم",
            Active = true,
            UserName = "m",
            Password = _passwordHasher.Hash(InitialPassword),
            Gender = Domain.Enums.Gender.Female,
            CreatedById = _creationBy,
            TenantId = tenantId,
            CreationTime = _creationTime
        };
        sec.UserRoles =
        [
            new UserRole
            {
                RoleId = (byte)Domain.Enums.Roles.Secretary,
                CreatedById = _creationBy,
                TenantId = tenantId,
                CreationTime = _creationTime,
                Active = true
            },
        ];
        return sec;
    }

    #endregion

    #region Settings

    private Setting[] GetSettings()
    {
        return
        [
            new Setting
            {
                TenantId = tenantId,
                Key = Shared.Constants.SettingKeys.IsToman,
                Value = "1"
            },
            new Setting
            {
                TenantId = tenantId,
                Key = Shared.Constants.SettingKeys.KavenegarApiKey,
                Value = "KavenegarApiKey"
            },
            new Setting
            {
                TenantId = tenantId,
                Key = Shared.Constants.SettingKeys.KavenegarSender,
                Value = "KavenegarSender"
            },
            new Setting
            {
                TenantId = tenantId,
                Key = Shared.Constants.SettingKeys.TaxPercent,
                Value = "0"
            }
        ];
    }

    #endregion

    #region Items

    private Item[] GetPayTypes()
    {
        return
        [
            new Item("نقدی"),
            new Item("کارت به کارت"),
            new Item("پوز"),
            new Item("چک"),
            new Item("تنخواه"),
            new Item("بدهی"),
            new Item("تخفیف")
        ];
    }

    private Item[] GetExpenseTypes()
    {
        return
        [
            new Item("حقوق و دستمزد"),
            new Item("قبوض")
        ];
    }

    private Item[] GetProjectTypes()
    {
        return
        [
            new Item("بارداری"),
            new Item("دورپیچ"),
            new Item("نوزادی"),
            new Item("ماهگرد"),
            new Item("خانوادگی"),
            new Item("تولدی"),
            new Item("عروس")
        ];
    }

    private Item[] GetProductGroups()
    {
        return
        [
            new Item("شاسی"),
            new Item("قاب"),
            new Item("چاپ"),
            new Item("آلبوم"),
            new Item("ترکیبی"),
            new Item("فایل ادیت شده")
        ];
    }

    private Item[] GetDesignerSteps()
    {
        return
        [
            new Item("در دست طراحی") { Color = "#17a6ee" },
            new Item("در انتظار تایید مشتری") { Color = "#072ab6" },
            new Item("آماده برای چاپ") { Color = "#1eae9e" },
            new Item("چاپخانه") { Color = "#238546" },
            new Item("آماده برای تحویل") { Color = "#03dd07" }
        ];
    }

    private Item[] GetEditorSteps()
    {
        return
        [
            new Item("ارتباط با مشتری برای انتخاب آهنگ") { Color = "#2875a4" },
            new Item("در دست تدوین") { Color = "#12af90" },
            new Item("در انتظار تایید مشتری") { Color = "#0a54cd" }
        ];
    }

    #endregion

    #region ProjectStatus

    private ProjectStatus[] GetProjectStatuses()
    {
        ProjectStatus[] projectStatuses =
        [
            new ProjectStatus
            {
                Title = "شروع نشده",
                Color = "#564e4e"
            },
            new ProjectStatus
            {
                Title = "در حال انجام",
                Color = "#c3b94b"
            },
            new ProjectStatus
            {
                Title = "در انتظار تسویه",
                Color = "#73be27"
            },
            new ProjectStatus
            {
                Title = "آماده برای طراحی و تدوین",
                Color = "#1887dc",
                StepKey = Domain.Enums.ProjectStatuses.ReadyForWorking
            },
            new ProjectStatus
            {
                Title = "موفق",
                Color = "#12ed02",
                StepKey = Domain.Enums.ProjectStatuses.SuccessFinished
            },
            new ProjectStatus
            {
                Title = "ناموفق",
                Color = "#f20202",
                StepKey = Domain.Enums.ProjectStatuses.FailedFinished
            }
        ];
        for (int i = 0; i < projectStatuses.Length; i++)
        {
            var projectStatus = projectStatuses[i];
            projectStatus.Priority = i + 1;
            projectStatus.Active = true;
            projectStatus.CreatedById = _creationBy;
            projectStatus.CreationTime = _creationTime;
            projectStatus.TenantId = tenantId;
            projectStatus.Description = projectStatus.Title;
        }

        return projectStatuses;
    }

    #endregion
}