using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.NotifyHelper;
using KeyWords = Studio.Domain.Enums.NotificationTemplateKeyWords;

namespace Studio.Application.Features.Tenants.SeedData;

public class TenantCreatedSeedData(IStudioUnitOfWork _uow, int tenantId)
{
    private readonly DateTime _creationTime = DateTime.UtcNow;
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

        _uow.NotificationTemplates.AddRange(GetNotificationTemplates());

        #endregion

        #region ProjectStatus

        _uow.ProjectStatuses.AddRange(GetProjectStatuses());

        #endregion

        await _uow.SaveChangesAsync(cancellationToken);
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
            Password = "1",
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
            Password = "1",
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

    #region NotificationTemplates

    private NotificationTemplate[] GetNotificationTemplates()
    {
        NotificationTemplate[] notificationTemplates =
        [
            new NotificationTemplate
            {
                Key = Welcome.WelcomeFamilyAfterRegisterKey,
                Title = "خوش آمدگویی به خانواده پس از ثبت در سامانه",
                Keywords = Welcome.Keys.GetAllKeys,
                DescForUser =
                    "زمانی که خانواده ای را در سامانه ثبت می کنید پیامک ارسال می شود.            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود",
                TemplateText =
                    "سلام خانواده‌ی عزیز {{عنوان خانواده}}! 👋🎉 خیلی خوشحالیم که به جمع ما پیوستید! 🤗 از این به بعد لحظه‌های قشنگتون رو کنار هم ثبت می‌کنیم. 📸✨  اگه سوالی داشتید، ما همیشه اینجاییم. منتظرتون هستیم! ❤️"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._1,
                Title = "اولین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "اولین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶💖 یک ماه از اومدن یه فرشته‌ی کوچولو به دنیای شما گذشته! ✨💕  {{نام فرزند}} حالا یک ماهه شده… یک ماه پر از حسای قشنگ، اولین نگاه‌ها، اولین نوازش‌ها و اون بوی شیرین نوزادی که تموم خستگی‌های دنیا رو از یادتون می‌بره! 😍  یک ماه پر از شب‌بیداری‌های عاشقانه، بغل‌های گرم و لبخندهایی که دلتون رو آب می‌کنه. چقدر زود گذشت، نه؟ 🥰  امیدواریم این روزای طلایی، همیشه توی قلبتون موندگار باشه. ما هم کنار شما هستیم تا لحظه‌های شیرینش رو برای همیشه ثبت کنیم. 📸✨  ماهگرد اول {{نام فرزند}} عزیز مبارک! 🎂🎊💕",
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._2,
                Title = "دومین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "2 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 ۲ ماه پیش یه معجزه‌ی کوچیک وارد زندگیتون شد و همه چیزو قشنگ‌تر کرد! 💖  {{نام فرزند}} روز به روز داره بزرگ‌تر می‌شه و خنده‌هاش شیرین‌تر! 😍 این روزای طلایی رو از دست ندید، ما هم کنار شما هستیم تا موندگارشون کنیم. 📸✨  ماهگرد {{نام فرزند}} عزیز مبارک! 🎊💛",
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._3,
                Title = "سومین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "3 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 ۳ ماه گذشت و {{نام فرزند}} کوچولوی شما داره هر روز شیرین‌تر می‌شه! 💖✨  ۳ ماه پر از بغل‌های گرم، خنده‌های دلبرانه و کلی لحظه‌ی ناب که هیچ‌وقت فراموش نمی‌شه. 😍 ما هم اینجاییم تا این خاطرات رو برای همیشه موندگار کنیم. 📸💛  ماهگرد {{نام فرزند}} عزیز مبارک! 🎂🎈"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._4,
                Title = "چهارمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "4 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👼 ۴ ماه پیش یه فرشته‌ی کوچولو به دنیای شما اومد و همه چیزو تغییر داد! 💕👶  {{نام فرزند}} هر روز داره بزرگ‌تر و شیرین‌تر می‌شه و شما هم دارین قشنگ‌ترین روزای زندگی‌تون رو تجربه می‌کنید! 😍 بی‌صبرانه منتظریم تا این لحظه‌های شیرین رو ثبت کنیم.  ماهگرد {{نام فرزند}} عزیز مبارک! 🎁🎊"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._5,
                Title = "پنجمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "5 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👣 ۵ ماهه که {{نام فرزند}} با خنده‌ها و شیرین‌زبونی‌هاش، دنیای شما رو قشنگ‌تر کرده! 😍💖  هر روز که می‌گذره، یه تغییر جدید، یه حرکت جدید، یه لحظه‌ی ناب! 🌟 ما هم اینجاییم تا کمک کنیم این لحظه‌ها رو برای همیشه نگه دارید. 📸✨  ماهگرد {{نام فرزند}} عزیز مبارک! 🎂🎈"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._6,
                Title = "ششمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "6 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 نیم‌سال از وقتی که {{نام فرزند}} اومده گذشته! 😍🎂  ۶ ماه پر از اولین لبخندها، اولین غلت زدن‌ها و کلی حس ناب پدر و مادری! 🥰 هر روزش یه خاطره‌ی قشنگه که ارزش ثبت کردن داره.  ماهگرد {{نام فرزند}} عزیز مبارک! 🎊💖"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._7,
                Title = "هفتمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "7 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👼 ۷ ماه از وقتی که {{نام فرزند}} با حضورش دنیای شما رو قشنگ‌تر کرده، گذشته! 🌟  دستای کوچولوش، خنده‌های شیرینش و نگاه پر از عشقش، هر روز براتون یه دنیا شادی آورده. 💖 منتظریم تا این لحظه‌های شیرین رو برای همیشه موندگار کنیم! 📸✨  ماهگرد {{نام فرزند}} عزیز مبارک! 🎁💛"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._8,
                Title = "هشتمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "8 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 ۸ ماه از اومدن {{نام فرزند}} به دنیای قشنگتون گذشته و چقدر زود داره بزرگ می‌شه! 😍✨  ۸ ماه پر از خنده‌های شیرین، نگاه‌های معصومانه و کلی خاطره‌ی دوست‌داشتنی! 💕 ما مشتاقیم که این لحظه‌های ناب رو براتون ثبت کنیم.  ماهگرد {{نام فرزند}} عزیز مبارک! 🎂🎈"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._9,
                Title = "نهمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "9 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 ۹ ماه پیش یه کوچولوی دوست‌داشتنی به دنیای شما اومد و همه چیزو قشنگ‌تر کرد! 💖✨  حالا {{نام فرزند}} نازنین ۹ ماهه شده! 🎂🎈 ۹ ماه پر از اولین لبخندها، اولین شیرین‌کاری‌ها و کلی عشق بی‌نهایت! 😍 هر روزی که می‌گذره، دنیای شما با حضورش قشنگ‌تر و رنگی‌تر می‌شه.  ما هم مشتاقیم که این لحظه‌های ناب رو برای همیشه موندگار کنیم. 📸💛  ماهگرد {{نام فرزند}} عزیز مبارک! 🎊💕"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._10,
                Title = "دهمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "10 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 ده ماه پیش یه فرشته‌ی کوچولو به دنیای شما اومد و همه چیزو قشنگ‌تر کرد! 💖✨  {{نام فرزند}} عزیزمون حالا ۱۰ ماهه شده! 🎂🎈 ده ماه پر از خنده‌های دلبرانه، بغل‌های گرم و لحظه‌های دوست‌داشتنی که هر روز قشنگ‌ترش کرده. 🥰  امیدواریم این روزای شیرین همیشه براتون موندگار باشه. ما هم کنار شماییم تا زیبایی‌شون رو ثبت کنیم. 📸💛  ماهگرد {{نام فرزند}} عزیز مبارک! 🎊💕"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard._11,
                Title = "یازدهمین ماهگرد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "11 امین ماهگرد فرزند اطلاع رسانی می شود که برای هر فرزند یکبار این پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👣 یازده ماهه که {{نام فرزند}} کوچولوی نازنین، دنیای شما رو قشنگ‌تر کرده! 💕🎂  یازده ماه پر از خنده‌های شیرین، بغل‌های گرم و لحظه‌های دوست‌داشتنی… چقدر زود داره بزرگ می‌شه! 😍 ما هم خوشحالیم که می‌تونیم زیبایی این لحظه‌ها رو براتون ثبت کنیم. 📸✨  ماهگرد {{نام فرزند}} عزیز مبارک! 🎈💖"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.Mahgard.Year,
                Title = "سالگرد تولد فرزند",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.ChildName}",
                DescForUser =
                    "سالگرد تولد فرزند خانواده هر سال اطلاع رسانی می شود اگر خانواده ای چند فرزند داشته باشد برای هر کدام به صورت مجزا پیامک ارسال می شود            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 امروز یه روز خاصه، چون تولد فرشته‌ی کوچولوی شما، {{نام فرزند}} عزیزه! 🎂🎈  چقدر زود گذشت! یه سال دیگه پر از خنده‌های دلبرانه، اولین کلمات، اولین قدم‌ها و کلی خاطره قشنگ. 💕 ما هم خوشحالیم که می‌تونیم این لحظه‌های شیرین رو براتون ثبت کنیم. 📸✨  تولد این کوچولوی دوست‌داشتنی مبارک! 🥳🎁"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.FatherBirthDate,
                Title = "سالگرد تولد مرد خانواده",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.FatherName}",
                DescForUser =
                    "در صورتی که تاریخ تولد مرد خانواده مشخص باشد طبق تاریخ تبریک تولد ارسال می شود.            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉🎂 امروز یه روز خاص و پر از حس خوبه، چون تولد {{نام مرد}} عزیز، تکیه‌گاه و قهرمان خانواده‌ست! 💪🎊  {{نام مرد}} جان، تولدت مبارک! 🎁🎈 امیدواریم این سال جدید از زندگیت پر از شادی، سلامتی و لحظه‌های شیرین کنار عزیزانت باشه. 🌟 لبخندت همیشگی، دلت آروم و مسیرت پر از موفقیت و عشق!  ما هم اینجاییم تا زیبایی این روز رو برای همیشه موندگار کنیم. 📸✨  بهترین آرزوها برای تو در این روز خاص! ❤️🥳"
            },
            new NotificationTemplate
            {
                Key = Domain.Enums.NotificationTemplateKeys.MotherBirthDate,
                Title = "سالگرد تولد خانم خانواده",
                Keywords = $"{KeyWords.FamilyTitle}-{KeyWords.MotherName}",
                DescForUser =
                    "در صورتی که تاریخ تولد خانم خانواده مشخص باشد طبق تاریخ تبریک تولد ارسال می شود.            می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود            در غیراینصورت اطلاع رسانی انجام نمی شود            ",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🎉🎂  امروز روزی‌ست که آسمان مهربان‌تر شده، روز شکفتن گلی که عطر حضورش، خانه را پر از عشق کرده… {{نام بانو}} عزیز، تولدت مبارک! 💖🎁  چه افتخاریست برای دنیا که تو را دارد، برای لحظه‌ها که با لبخندت طلایی می‌شوند، و برای قلب‌هایی که با مهرت آرام می‌گیرند… ✨🌷  تو، معنای لطافت و عشق در این خانه‌ای، گرمای آرامش در روزهای سخت، و شعری که هر روز، در دل عزیزانت تکرار می‌شود…  امیدواریم امسال برایت پر از رویاهای برآورده‌شده باشد، پر از خنده‌های بی‌دلیل، لحظه‌های ناب و آغوش‌هایی که گرمایشان تا ابد در خاطرت بماند… 💫❤️  همیشه باش، همیشه بخند، همیشه بدرخش… این روز قشنگ، برای همیشه ماندگار باد! 🎊🎂✨"
            },
            //new NotificationTemplate
            //{
            //    Key = CancelSchedule.CancelScheduleKey,
            //    Title = "لغو نوبت",
            //    Keywords = CancelSchedule.Keys.GetAllKeys,
            //    DescForUser = "زمانی که نوبتی را حذف می کنیم سوالی پرسیده می شود که آیا مایل به ارسال پیامک لغو نوبت هستین یا نه که با زدن بله و فعال بودن این پیام برای خانواده پیامکی ارسال خواهد شد",
            //    TemplateText = "سلام {{عنوان خانواده}} عزیز 🌸  نوبت شما برای تاریخ {{تاریخ نوبت}} و ساعت {{ساعت نوبت}} لغو شده است.   در صورت نیاز به تنظیم مجدد نوبت، خوشحال می‌شویم با ما تماس بگیرید یا از طریق سیستم رزرو آنلاین ما اقدام کنید. 💬  از همراهی شما سپاسگزاریم و امیدواریم به زودی دیدارتون کنیم! 😊"
            //},
            new NotificationTemplate
            {
                Key = ScheduleNotify.CancelScheduleReasonKey,
                Title = "لغو نوبت",
                Keywords = ScheduleNotify.Keys.GetAllKeysForCancel,
                DescForUser = "زمانی که نوبتی با این نوع لغو می شود این پیام برای شخصی که انتخاب کردید ارسال می شود",
                TemplateText =
                    "سلام {{نام پرسنل}} نوبت {{عنوان خانواده}} برای تاریخ {{تاریخ نوبت}} و ساعت {{ساعت نوبت}} به علت {{علت لغو}} لغو شده است.   در صورت نیاز اقدام مقتضی مبذول گردد! 😊"
            },
            new NotificationTemplate
            {
                Key = FailedProject.FailedProjectReasonKey,
                Title = "عدم موفقیت پروژه",
                Keywords = FailedProject.Keys.GetAllKeys,
                DescForUser =
                    "زمانی که پروژه ای با این نوع ناموفق می شود این پیام برای شخصی که انتخاب کردید ارسال می شود",
                TemplateText = "پروژه شکست خورد"
            },
            new NotificationTemplate
            {
                Key = DesignerStepChange.DesignerStepChangeKey,
                Title = DesignerStepChange.DesignerStepChangeTitle,
                Keywords = DesignerStepChange.Keys.GetAllKeysForDesignerStepChange,
                DescForUser = DesignerStepChange.DesignerStepChangeUserDesc,
                TemplateText = DesignerStepChange.DesignerStepChangeText
            },
            new NotificationTemplate
            {
                Key = DesignerStepChange.DesignerStepChangeToPreKey,
                Title = DesignerStepChange.DesignerStepChangeToPreTitle,
                Keywords = DesignerStepChange.Keys.GetAllKeysForDesignerStepChangeToPre,
                DescForUser = DesignerStepChange.DesignerStepChangeToPreUserDesc,
                TemplateText = DesignerStepChange.DesignerStepChangeToPreText
            },
            new NotificationTemplate
            {
                Key = EditorStepChange.EditorStepChangeKey,
                Title = EditorStepChange.EditorStepChangeTitle,
                Keywords = EditorStepChange.Keys.GetAllKeysForEditorStepChange,
                DescForUser = EditorStepChange.EditorStepChangeUserDesc,
                TemplateText = EditorStepChange.EditorStepChangeText
            },
            new NotificationTemplate
            {
                Key = EditorStepChange.EditorStepChangeToPreKey,
                Title = EditorStepChange.EditorStepChangeToPreTitle,
                Keywords = EditorStepChange.Keys.GetAllKeysForEditorStepChangeToPre,
                DescForUser = EditorStepChange.EditorStepChangeToPreUserDesc,
                TemplateText = EditorStepChange.EditorStepChangeToPreText
            },
            new NotificationTemplate
            {
                Key = PayUrl.PayUrlKey,
                Title = "لینک پرداخت",
                Keywords = PayUrl.Keys.GetAllPayUrlKeys,
                DescForUser = "لینک پرداخت",
                TemplateText =
                    "سلام {{عنوان خانواده}} عزیز  لطفا از طریق لینک زیر مبلغ {{مبلغ}} را پرداخت کنید  {{لینک}}  با تشکر"
            },
            new NotificationTemplate
            {
                Key = PayUrl.PayResultKey,
                Title = "رسید پرداخت",
                Keywords = PayUrl.Keys.GetAllPayResultKeys,
                DescForUser = "رسید پرداخت",
                TemplateText =
                    "خانواده عزیز {{عنوان خانواده}} 🎉 پرداخت شما در سامانه ثبت شد    📅 تاریخ: {{تاریخ}}  ⏰ ساعت: {{ساعت}}  💰 مبلغ: {{مبلغ}}  👤 ثبت توسط: {{دریافت کننده}}    از اعتماد شما بی‌نهایت سپاسگزاریم! 💖"
            },
            new NotificationTemplate
            {
                Key = ScheduleNotify.AfterReservScheduleKey,
                Title = "پس از رزرو نوبت",
                Keywords = ScheduleNotify.Keys.GetAllKeysForReserv,
                DescForUser =
                    "زمانی که نوبت برای خانواده ثبت می شود نهایتا پس از یک دقیقه اطلاعات نوبت رزرو شده برای خانواده ارسال می شود. می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود در غیراینصورت اطلاع رسانی انجام نمی شود",
                TemplateText =
                    "سلام {{عنوان خانواده}} عزیز! 🌟  نوبت شما با موفقیت ثبت شد.  اطلاعات نوبت: - تاریخ: {{تاریخ نوبت}} - ساعت: {{ساعت نوبت}}  ممنون که به ما اعتماد کردید. خیلی منتظریم روز نوبت ببینیمتون و بهترین لحظات رو کنار هم رقم بزنیم.   هر سوالی هم داشتید با ما در تماس باشید! 📞"
            },
            new NotificationTemplate
            {
                Key = ScheduleReminder.ScheduleReminderKey,
                Title = "یادآوری نوبت",
                Keywords = ScheduleReminder.Keys.GetAllKeys,
                DescForUser =
                    "می توانید چند ساعت مانده به نوبت ثبت شده به خانواده یادآوری کنید که در زمان مقرر در آتلیه حاضر شوند",
                TemplateText =
                    "سلام {{عنوان خانواده}} عزیز! 🌺  دوست داشتیم یادآوری کنیم که نوبت شما در آتلیه ما در تاریخ {{تاریخ نوبت}} و ساعت {{ساعت نوبت}} تنظیم شده است.  لطفاً ۱۰ دقیقه زودتر به آتلیه تشریف بیارید تا همه چیز به بهترین شکل ممکن آماده باشه.  خیلی منتظریم که شما رو ببینیم و لحظات خاصی رو ثبت کنیم! 🚀",
                SendHoursToEvent = 24
            },
            new NotificationTemplate
            {
                Key = InvoiceUrl.InvoiceUrlKey,
                Title = "جزئیات فاکتور پس از ثبت و ویرایش فاکتور",
                Keywords = InvoiceUrl.Keys.GetAllKeys,
                DescForUser =
                    "زمانی که فاکتور ثبت می شود و اقلام فاکتور مشخص می شود اطلاع رسانی انجام می شود. و همینطور زمانی که فاکتوری را ویرایش می کنید و اقلام فاکتور را تغییر میدین مجدد این پیامک ارسال می شود. می توانید مشخص کنید که پیامک برای آقا,خانم یا هردو آن ها ارسال شود و اگر برای خانواده شماره آقا و خانم مشخص شده باشد اطلاع رسانی انجام می شود در غیراینصورت اطلاع رسانی انجام نمی شود",
                TemplateText =
                    "خانواده‌ی عزیز {{عنوان خانواده}}! 🧡  فاکتور شما ثبت/بروزرسانی شد. 💰 مبلغ کل: {{مجموع فاکتور}} 🎁 تخفیف: {{مجموع تخفیف}} 📌 مانده حساب: {{مانده حساب}} هر سوالی داشتید، ما در خدمتیم! ✨😊",
                SendHoursToEvent = 1
            },
        ];
        for (int i = 0; i < notificationTemplates.Length; i++)
        {
            var notificationTemplate = notificationTemplates[i];
            notificationTemplate.Priority = i + 1;
            notificationTemplate.Active = false;
            notificationTemplate.SendDaysToEvent = 10;
            notificationTemplate.TenantId = tenantId;
            notificationTemplate.SendToMother = true;
            notificationTemplate.SendToFather = true;
            notificationTemplate.CreatedById = _creationBy;
            notificationTemplate.CreationTime = _creationTime;
            notificationTemplate.SendSms = true;
            notificationTemplate.IsBaseTemplate = true;
        }

        return notificationTemplates;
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