using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Events;

namespace Studio.Application.Features.Tenants.EventHandlers;

public class TenantCreatedEventHandler(IStudioUnitOfWork _uow, TenantCreatedEvent tenant)
{
    private readonly DateTime _creationTime = DateTime.UtcNow;
    private readonly Guid _creationBy = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF");
    public async Task Raise(CancellationToken cancellationToken)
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
        var payTypes = GetPayTypes();
        for (int i = 0; i < payTypes.Length; i++)
        {
            payTypes[i].Priority = (short)(i + 1);
            payTypes[i].CategoryId = ((short)Domain.Enums.Categories.PayType);

        }
        _uow.Items.AddRange(payTypes);
        #endregion
        #region ExpenseTypes
        var expenseTypes = GetExpenseTypes();
        for (int i = 0; i < expenseTypes.Length; i++)
        {
            expenseTypes[i].Priority = (short)(i + 1);
            expenseTypes[i].CategoryId = ((short)Domain.Enums.Categories.ExpenseType);
        }
        _uow.Items.AddRange(expenseTypes);
        #endregion
        #region PhotoTopics
        var photoTopics = GetPhotoTopics();
        for (int i = 0; i < photoTopics.Length; i++)
        {
            photoTopics[i].Priority = (short)(i + 1);
            photoTopics[i].CategoryId = ((short)Domain.Enums.Categories.PhotoTopic);
        }
        _uow.Items.AddRange(photoTopics);
        #endregion
        foreach (var item in _uow.Items)
        {
            item.Active = true;
            item.TenantId = tenant.TenantId;
            item.CreatedById = _creationBy;
            item.CreationTime = _creationTime;
        }
        #endregion
        #region InvoiceStatus
        _uow.InvoiceStatuses.AddRange(GetInvoiceStatuses());
        #endregion
        #region ProductGroups
        _uow.ProductGroups.AddRange(GetProductGroups());
        #endregion
        await _uow.SaveChangesAsync(cancellationToken);
    }
    #region Users
    private User InsertAdmin()
    {
        var admin = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "مدیر",
            LastName = "سیستم",
            Active = true,
            UserName = "admin",
            Password = "1",
            Gender = Domain.Enums.Gender.Male,
            CreatedById = _creationBy,
            TenantId = tenant.TenantId,
            CreationTime = _creationTime,
            Roles = _uow.Roles.Where(x => x.Id == (byte)Domain.Enums.Roles.Admin).ToList()
        };
        return admin;
    }
    private User GetSecretary()
    {
        return new User
        {
            Id = Guid.NewGuid(),
            FirstName = "منشی",
            LastName = "سیستم",
            Active = true,
            UserName = "m",
            Password = "1",
            Gender = Domain.Enums.Gender.Female,
            CreatedById = _creationBy,
            TenantId = tenant.TenantId,
            CreationTime = _creationTime,
            Roles = _uow.Roles.Where(x => x.Id == (byte)Domain.Enums.Roles.Secretary).ToList()
        };
    }
    #endregion
    #region Settings
    private Setting[] GetSettings()
    {
        return
        [
            new Setting
            {
                TenantId = tenant.TenantId,
                Key = Shared.Constants.SettingKeys.IsToman,
                Value = "1"
            },
            new Setting
            {
                TenantId = tenant.TenantId,
                Key = Shared.Constants.SettingKeys.KavenegarApiKey,
                Value = "KavenegarApiKey"
            },
            new Setting
            {
                TenantId = tenant.TenantId,
                Key = Shared.Constants.SettingKeys.KavenegarSender,
                Value = "KavenegarSender"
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
            new Item("اجاره"),
            new Item("حقوق و دستمزد"),
            new Item("چاپخونه"),
            new Item("قابسازی"),
            new Item("اسنپ یا پیک"),
            new Item("قبوض"),
            new Item("تنخواه"),
            new Item("دکور"),
            new Item("خرید ملزومات"),
            new Item("متفرقه"),
            new Item("وام")
        ];
    }
    private Item[] GetPhotoTopics()
    {
        return
        [
            new Item("بارداری"),
            new Item("دورپیچ"),
            new Item("نوزادی"),
            new Item("ماهگرد"),
            new Item("خانوادگی"),
            new Item("تولدی"),
            new Item("هدیه")
        ];
    }
    #endregion
    #region InvoiceStatus
    private InvoiceStatus[] GetInvoiceStatuses()
    {
        InvoiceStatus[] invoiceTypes =
        [
            new InvoiceStatus
            {
                //Incomplete
                Title = "پیش فاکتور",
                NotificationTemplate = "",
            },
            new InvoiceStatus
            {
                //WaitForAcceptCustomer
                Title = "در انتظار تایید مشتری",
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما منتظر تایید شما برای ارسال به چاپخانه هست",
            },
            new InvoiceStatus
            {
                //WaitForPay
                Title = "در انتظار انتخاب توسط مشتری",
                NotificationTemplate = "",
            },
            new InvoiceStatus
            {
                //ReadyToDesign
                Title = "آماده برای طراحی",
                NotificationTemplate = "",
            },
            new InvoiceStatus
            {
                //Designing
                Title = "در دست طراحی",
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما در دست طراحی قرار گرفته است",
            },
            new InvoiceStatus
            {
                //ReadyForPrint
                Title = "آماده برای چاپ",
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما آماده چاپ هست",
            },
            new InvoiceStatus
            {
                //SendToPrintingHouse
                Title = "ارسال به چاپخانه",
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما به چاپخانه ارسال شد",
            },
            new InvoiceStatus
            {
                //ReadyToDeliver
                Title = "آماده تحویل",
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما آماده تحویل هست",
            },
            new InvoiceStatus
            {
                //DeliveredToCustomer
                Title = "تحویل به مشتری",
                NotificationTemplate = ""
            }
        ];
        for (int i = 0; i < invoiceTypes.Length; i++)
        {
            var invoiceType = invoiceTypes[i];
            invoiceType.Priority = i + 1;
            invoiceType.Active = true;
            invoiceType.IsEditable = true;
            invoiceType.IsRemovable = false;
            invoiceType.CreatedById = _creationBy;
            invoiceType.CreationTime = _creationTime;
            invoiceType.TenantId = tenant.TenantId;
            invoiceType.SendToFather = false;
            invoiceType.SendToMother = false;
        }
        return invoiceTypes;
    }
    #endregion
    #region ProductGroups
    private ProductGroup[] GetProductGroups()
    {
        ProductGroup[] productGroups =
        [
            new ProductGroup("شاسی"),
            new ProductGroup("قاب"),
            new ProductGroup("چاپ"),
            new ProductGroup("آلبوم"),
            new ProductGroup("ترکیبی"),
            new ProductGroup("فایل ادیت شده")
        ];
        for (int i = 0; i < productGroups.Length; i++)
        {
            var productGroup = productGroups[i];
            productGroup.Active = true;
            productGroup.CreationTime = _creationTime;
            productGroup.CreatedById = _creationBy;
            productGroup.TenantId = tenant.TenantId;
        }
        return productGroups;
    }

    #endregion
}