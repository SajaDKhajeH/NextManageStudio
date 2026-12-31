using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.Tags;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Tenants.SeedData;

public class TenantCreatedSeedData(IStudioUnitOfWork _uow, Common.Interfaces.IPasswordHasher _passwordHasher, int tenantId, bool isToman = true)
{
    /// <summary>User name of the tenant's first Admin.</summary>
    public const string AdminUserName = "admin";

    /// <summary>Booking method given to every booking made on the website.</summary>
    public const string WebsiteBookingMethodTitle = "وب‌سایت";

    /// <summary>
    /// One-time password of the tenant's first Admin (SEC-A07): random per tenant, returned once by CreateTenant and
    /// stored only as a hash. Replaces the shared default "1".
    /// </summary>
    public string AdminPassword { get; } = TenantAdminPassword.New();

    private readonly DateTime _creationTime = DateTime.Now;
    private readonly long _creationBy = Constants.SeedConstants.AdminId;

    /// <summary>
    /// Stages and saves the tenant's seed data inside the caller's transaction (APP-004): returns a failed
    /// <see cref="Result"/> instead of throwing, and opens no transaction of its own — the caller commits or rolls back.
    /// </summary>
    public async Task<Result> InsertAllAsync(CancellationToken cancellationToken)
    {
        #region Users

        // Only the Admin is seeded; the Admin creates the rest of the staff (SEC-A07: no default secretary account).
        var admin = InsertAdmin();
        _uow.Users.Add(admin);

        #endregion

        #region Settings

        _uow.Settings.AddRange(GetSettings());

        #endregion

        #region SiteProfile

        SiteProfile siteProfile;

        siteProfile = new SiteProfile { TenantId = tenantId, Enabled = false, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        _uow.SiteProfiles.Add(siteProfile);
        _uow.BookingPatterns.AddRange(BookingPatternKinds.All.Select(k => new BookingPattern
        {
            TenantId = tenantId, Kind = k, Title = BookingPatternKinds.DefaultTitle(k), Active = true
        }));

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

        #region BookingMethods

        var bookingMethods = GetBookingMethods();
        for (int i = 0; i < bookingMethods.Length; i++)
        {
            bookingMethods[i].Priority = (short)(i + 1);
            bookingMethods[i].CategoryId = ((short)Domain.Enums.Categories.BookingMethod);
        }

        siteProfile.WebsiteBookingMethod = bookingMethods.Single(x => x.Title == WebsiteBookingMethodTitle);
        basicDatas.AddRange(bookingMethods);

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

        #region Simple lists

        basicDatas.AddRange(GetSimpleLists());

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

        #region Tags

        _uow.TagGroups.AddRange(GetTagGroups());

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

        var result = await _uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return result;

        await StageProjectTypeRuleTemplatesAsync(cancellationToken);
        return await _uow.SaveChangesAsync(cancellationToken);
    }


    /// <summary>
    /// Each project type gets its own copy of the base "project rules" template, linked through the navigation so it is
    /// saved with the rest (was: the base template re-queried and one save per project type).
    /// </summary>
    private async Task StageProjectTypeRuleTemplatesAsync(CancellationToken cancellationToken)
    {
        var projectTypes = await _uow.Items
            .Where(x => x.TenantId == tenantId)
            .Where(x => x.CategoryId == (short)Domain.Enums.Categories.ProjectType)
            .ToListAsync(cancellationToken);
        if (projectTypes.Count == 0)
            return;

        var template = await _uow.NotificationTemplates
            .Where(x => x.TenantId == tenantId && x.Key == ProjectRules.ProjectRulesKey && x.IsBaseTemplate)
            .SingleAsync(cancellationToken);

        foreach (var projectType in projectTypes)
        {
            var copy = Domain.NotifyHelper.Notification.CloneTemplate(template);
            copy.Title += $"({projectType.Title})";
            _uow.NotificationTemplates.Add(copy);
            projectType.NotificationTemplate = copy;
        }
    }

    #region Users

    private User InsertAdmin()
    {
        var admin = new User
        {
            FirstName = "مدیر",
            LastName = "سیستم",
            Active = true,
            UserName = AdminUserName,
            Password = _passwordHasher.Hash(AdminPassword),
            MustChangePassword = true,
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
                Value = isToman ? "1" : "0"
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

    private Item[] GetBookingMethods()
    {
        return
        [
            new Item("تلفنی"),
            new Item("حضوری"),
            new Item("فضای مجازی"),
            new Item(WebsiteBookingMethodTitle)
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

    /// <summary>
    /// Title-only lists that forms ask for, so a new studio does not meet an empty list in the middle of its work. The
    /// studio edits them in BasicData.aspx. Lists that need a message template of their own (failed project reasons, album
    /// steps) are not here.
    /// </summary>
    private static IEnumerable<Item> GetSimpleLists()
    {
        (Domain.Enums.Categories Category, string[] Titles)[] lists =
        [
            (Domain.Enums.Categories.DiscoveryMethod, ["اینستاگرام", "معرفی دوستان", "جست‌وجوی گوگل", "مشتری قبلی", "تبلیغات"]),
            (Domain.Enums.Categories.ScheduleCancelationReason,
                ["درخواست مشتری", "بیماری", "پرداخت نشدن بیعانه", "تغییر برنامهٔ مجموعه", "ثبت اشتباه"]),
            (Domain.Enums.Categories.TrackType, ["مشاوره و ثبت نوبت", "پیگیری پرداخت", "انتخاب عکس", "تحویل سفارش"]),
            (Domain.Enums.Categories.TrackFailureReason, ["قیمت", "پاسخگو نبودن مشتری", "انتخاب مجموعهٔ دیگر", "انصراف مشتری"])
        ];
        return lists.SelectMany(list => list.Titles.Select((title, i) => new Item(title)
        {
            CategoryId = (short)list.Category,
            Priority = (short)(i + 1)
        }));
    }

    /// <summary>
    /// Customer tags every new studio starts with. «خانم» / «آقا» are the words of the customer form. The lists are short
    /// because the form shows every tag at once. Existing studios without tags got the same rows from the migration
    /// <c>DefaultCustomerTags</c>.
    /// </summary>
    private IEnumerable<TagGroup> GetTagGroups()
    {
        string[] education = ["دیپلم و کمتر", "کاردانی", "کارشناسی", "کارشناسی ارشد", "دکتری"];
        (string Title, string Color, string[] Tags)[] groups =
        [
            ("شغل خانم", "#a8476a", ["خانه‌دار", "کارمند", "شغل آزاد", "فرهنگی", "پزشک", "کادر درمان", "مهندس", "وکیل", "آرایشگر", "دانشجو"]),
            ("شغل آقا", "#2f6690", ["کارمند", "شغل آزاد", "فرهنگی", "پزشک", "کادر درمان", "مهندس", "وکیل", "نظامی", "راننده", "دانشجو"]),
            ("تحصیلات خانم", "#8a5a9e", education),
            ("تحصیلات آقا", "#3d7a6c", education)
        ];
        return groups.Select((group, g) => new TagGroup
        {
            Title = group.Title,
            Color = group.Color,
            Priority = (short)(g + 1),
            TagGroupType = Domain.Enums.TagGroupTypes.Family,
            TenantId = tenantId,
            CreatedById = _creationBy,
            CreationTime = _creationTime,
            Tags = group.Tags.Select((title, t) => new Tag
            {
                Title = title,
                Priority = (short)(t + 1),
                TenantId = tenantId,
                CreatedById = _creationBy,
                CreationTime = _creationTime
            }).ToList()
        });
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