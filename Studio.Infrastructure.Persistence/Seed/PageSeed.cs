using Studio.Domain.Entities.Permissions;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class PageSeed
{
    public static Page[] Get()
    {
        return
        [
            new Page
            {
                Id = ((short)Pages.Dashboard),
                Title = "داشبورد",
                Name = "Dashboard.aspx",
                Priority = 1,
                ShowOnMenu = true,
                Icon = @"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Dashboard -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
           <path d='M3 13h8V3H3v10zm2-8h4v6H5V5zm16-2h-8v10h8V3zm-2 8h-4V5h4v6zM3 21h8v-8H3v8zm2-6h4v4H5v-4zm16-2h-8v10h8V13zm-2 8h-4v-4h4v4z' fill='black'/>
        </svg>
    </span>
</span>"
            },
            new Page
            {
                Id = 20,
                Title = "داشبورد مدیریت",
                Name = "AdminDashboard.aspx",
                Priority = 2,
                ShowOnMenu = false, // AdminDashboard.aspx was deleted from the frontend (FE-LOW-02); row kept so existing Permission rows stay valid
                Icon = @"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Management Dashboard -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M4 9h16v2H4zM2 5v14h20V5H2zm0-3h20c1.1 0 2 .938 2 2.063v15.874C24 21.062 23.1 22 22 22H2c-1.1 0-2-.938-2-2.063V4.063C0 2.937.9 2 2 2z' fill='black'/>
        </svg>
    </span>
</span>"},
            new Page { Id = 2, Title = "مدیریت پرسنل", Name = "Personnel.aspx", Priority = 10, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Users -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M16 11.5c1.649 0 3-.911 3-2.5S17.649 6.5 16 6.5c-1.648 0-3 .911-3 2.5s1.352 2.5 3 2.5zM8 11.5c1.649 0 3-.911 3-2.5S9.649 6.5 8 6.5C6.352 6.5 5 7.411 5 9s1.352 2.5 3 2.5zM16 13.5c-1.33 0-4 1.389-4 3V18h8v-1.5c0-1.611-2.67-3-4-3zM8 14.25c-2 0-5 .889-5 2.25V18h10v-1.5c0-1.361-3-2.25-5-2.25z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = ((short)Pages.Family), Title = "مدیریت خانواده ها", Name = "Family.aspx", Priority = 20, ShowOnMenu = true ,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Family -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M16.57 15.91c.38-.46.43-1.1.14-1.59A4.002 4.002 0 0013 12.99V12c0-2.21-1.79-4-4-4S5 9.79 5 12v.99a4.002 4.002 0 00-3.71 2.33c-.29.49-.24 1.13.14 1.59l1.15 1.39c.29.34.73.55 1.19.55h10.76c.46 0 .9-.21 1.19-.55l1.15-1.39zM10 14c-1.1 0-1.99-.9-1.99-2S8.9 10 10 10s2 .9 2 2-.9 2-2 2zm9 0a1.98 1.98 0 01-2-2 1.98 1.98 0 012-2' opacity='.3' fill='black'/>
        </svg>
    </span>
</span>"},
            new Page { Id = ((short)Pages.ManageInvoice), Title = "مدیریت فاکتورها", Name = "ManageInvoice.aspx", Priority = 30, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Invoice -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M21 11.5h-4V8h-4v5.5h.828c.8 0 1.559.312 2.117.867l1.758 1.758c.08.081.207.121.32.135a.45.45 0 00.32-.135l1.758-1.758c.558-.555 1.317-.867 2.117-.867H21V2H3v13h6.172c.8 0 1.558-.312 2.117-.867l1.758-1.758a.45.45 0 01.32-.135.45.45 0 01.32.135l1.758 1.758C16.442 14.821 17.2 15.133 18 15.133h3zm-9-7v5H5v-5h7z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 6, Title = "مدیریت پرداختی ها", Name = "FactorPaids.aspx", Priority = 50, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Payment -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M24 4v4H0V4c0-1 .9-2 2-2h20c1 0 2 1 2 2z' fill='black'/>
            <path d='M24 10v8c0 1-.9 2-2 2H2c-1 0-2-1-2-2v-8H0v2c0 1.1.9 2 2 2h20c1.1 0 2-1 2-2v-2h1z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 7, Title = "مدیریت کالاها", Name = "Products.aspx", Priority = 60, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Inventory -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M20 2H4C3.45 2 3 2.45 3 3v16a1 1 0 001 1h2v1c0 .55.45 1 1 1h10c.55 0 1-.45 1-1v-1h2a1 1 0 001-1V3c0-.55-.45-1-1-1zm-6 14h-4v-4h4v4zm1-6H9V4h6v6z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 8, Title = "هزینه ها", Name = "Cost.aspx", Priority = 70, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Expenses -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M17 17H7c-1.1 0-2 .9-2 2v1h14v-1c0-1.1-.9-2-2-2zM12 3c-1.1 0-2 .9-2 2v10c.53-.27 1.11-.45 1.72-.5a5.12 5.12 0 011-.06c.55 0 1.09 0 1.64.14.55.14 1.1.37 1.64.72V5c0-1.1-.9-2-2-2z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 9, Title = "ارسال پیامک", Name = "SendSms.aspx", Priority = 80, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Send SMS -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M3 3v13h5l5 5 5-5h5V3H3zm15 6h-8v2H9V9H5V7h3V5h1v2h8v2zm1 5.5h-8V11h-3v3.5H5v1h3h8h2v-1h-1z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 10, Title = "صف پیامک", Name = "QueueSMS.aspx", Priority = 90, ShowOnMenu = true ,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: SMS Queue -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M19 3H4c-1.1 0-2 .9-2 2v8c0 1.1.9 2 2 2h2v3l4-3h9c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm-2 9H6V6h11v6z' fill='black'/>
        </svg>
    </span>
</span>"},
            new Page { Id = 18, Title = "پیام های ارسالی", Name = "SentSms.aspx", Priority = 95, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Sent Messages -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M4 4v14l4-4h7l3 3V8l-3 3H8l-4-4zm16 10v3l-3-3h3z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 11, Title = "اطلاعات پایه", Name = "BasicData.aspx", Priority = 100, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Basic Info -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M17 17H7c-1.1 0-2 .9-2 2v1h14v-1c0-1.1-.9-2-2-2zm-5-14C7.59 3 4 6.59 4 11s3.59 8 8 8 8-3.59 8-8-3.59-8-8-8zM13 16h-2v-2h2v2zm0-4h-2V7h2v5z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = 12, Title = "گزارش ها", Name = "Reports.aspx", Priority = 110, ShowOnMenu = false, /* Reports.aspx was deleted from the frontend (FE-LOW-02); row kept for existing Permission rows */Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Reports -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M20 4h-3V3H7v1H4v16h16V4zm-5 4h-3V5h3v3zM7 5h3v3H7V5zm3 5H7v3h3v-3zm1 3v-3h3v3h-3zm-4 3v-3h3v3H7zm4 0v-3h3v3h-3zm4 0v-3h3v3h-3zM8 7h1v1H8V7zm4 0h1v1h-1V7zm0 3h1v1h-1v-1z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = ((short)Pages.ManageProject), Title = "مدیریت پروژه", Name = "ManageProject.aspx", Priority = 21, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Project Management -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M3 3v6c0 1.1.9 2 2 2h1v5.667c0 1.611 1.389 2.918 2.999 2.98 1.579-.062 2.953-1.313 2.975-2.876.013-.987-.518-1.887-1.351-2.314C11.999 14.084 12 14.043 12 14v-4h1.99c1.099 0 2-.9 2-2V3H3zm0-2h10v6.01c0 .55-.451 1.01-1.01 1.01H3V1zm10 8V3h8c.551 0 1 .449 1 1v5.01c0 .55-.451 1.01-1.01 1.01H11z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = ((short)Pages.DesignerSteps), Title = "آماده سازی عکس", Name = "DesignerProcessPhoto.aspx", Priority = 25, ShowOnMenu = true,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Photo Editing -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M5.5 7.5c0 .828-.672 1.5-1.5 1.5s-1.5-.672-1.5-1.5c0-.827.672-1.5 1.5-1.5s1.5.673 1.5 1.5zm6-6.5H0v14h12V1zm10 4c0-1.1-.9-2-2-2h-6v14h8V5zm-8 2c0 .552-.448 1-1 1H6v3h4c.552 0 1 .448 1 1v3h4c.552 0 1-.448 1-1v-2c0-.552-.448-1-1-1h-2c-.552 0-1-.448-1-1V5z' fill='black'/>
        </svg>
    </span>
</span>" },
            new Page { Id = ((short)Pages.EditorSteps), Title = "آماده سازی فیلم", Name = "EditorProcessVideo.aspx", Priority = 28, ShowOnMenu = true ,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Video Editing -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M3 3v7.126l6 2.753V10h9V5h-9V3H3zm9 8.126L8 8v8.126l4 1.834v1.04c-3.753-.679-4-5.018-4-5.018zm7 8.667v-2.667H8v2.667h11zm3 0h-2v-2.667c0-.527.472-.971 1-.973 0 0 1 .002 1 .973v2.667z' fill='black'/>
        </svg>
    </span>
</span>"},
            new Page { Id = ((short)Pages.AlbumSteps), Title = "آماده سازی آلبوم", Name = "DesignerProcessAlbum.aspx", Priority = 29, ShowOnMenu = true ,Icon=@"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Album Editing -->
<svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
  <rect x='3' y='3' width='18' height='18' rx='2' stroke='black' stroke-width='2' fill='none'/>
  <circle cx='8.5' cy='8.5' r='2' fill='black'/>
  <path d='M3 17 L8 12 L12 16 L16 11 L21 16 V19 C21 20.1 20.1 21 19 21 H5 C3.9 21 3 20.1 3 19 Z' fill='black'/>
</svg>
    </span>
</span>"}
            ,
            CustomerBalancesPage(),
            CustomerProfilePage(),
            ManagementReportsPage(),
            FlowsPage(),
            .. AlertPages(),
            .. SitePages(),
            .. SurveyPages(),
            .. ExecutionPages(),
            ContractTemplateEditorPage(),
            InvoiceTemplateEditorPage()
        ];
    }

    /// <summary>Invoice template editor (قالب فاکتور). Opened from Settings.aspx, so it is not a menu item. Admin by default.</summary>
    private static Page InvoiceTemplateEditorPage() => new()
    {
        Id = (short)Pages.InvoiceTemplateEditor, Title = "قالب فاکتور", Name = "InvoiceTemplateEditor.aspx", Priority = 131, ShowOnMenu = false,
        Icon = "<span class='menu-icon'><i class='fas fa-file-invoice'></i></span>"
    };

    /// <summary>Alert Center V2. Page 38 = view/act on alerts (menu key <c>alertcenter</c>); 39 = rules and settings, grantable to a secretary by the admin.</summary>
    /// <summary>Contract template editor (قالب قرارداد). Opened from Settings.aspx, so it is not a menu item. Admin by default.</summary>
    private static Page ContractTemplateEditorPage() => new()
    {
        Id = (short)Pages.ContractTemplateEditor, Title = "قالب قرارداد", Name = "ContractTemplateEditor.aspx", Priority = 130, ShowOnMenu = false,
        Icon = "<span class='menu-icon'><i class='fas fa-file-contract'></i></span>"
    };

    /// <summary>Booking website: the requests inbox (secretary, with a counter) and the settings page (admin). Hidden from the menu unless the studio has the website feature.</summary>
    private static Page[] SitePages() =>
    [
        new Page { Id = (short)Pages.SiteRequests, Title = "درخواست‌های وب‌سایت", Name = "SiteRequests.aspx", Priority = 7, ShowOnMenu = true,
            Icon = "<span class='menu-icon'><i class='fas fa-globe'></i></span>" },
        new Page { Id = (short)Pages.SiteSettings, Title = "تنظیمات وب‌سایت", Name = "SiteSettings.aspx", Priority = 8, ShowOnMenu = true,
            Icon = "<span class='menu-icon'><i class='fas fa-sliders-h'></i></span>" },
    ];

    private static Page[] AlertPages() =>
    [
        new Page { Id = (short)Pages.AlertCenter, Title = "مرکز هشدارها", Name = "AlertCenter.aspx", Priority = 5, ShowOnMenu = true,
            Icon = "<span class='menu-icon'><i class='fas fa-exclamation-circle'></i></span>" },
        new Page { Id = (short)Pages.AlertSettings, Title = "مدیریت قوانین و تنظیمات هشدار", Name = "AlertSettings.aspx", Priority = 6, ShowOnMenu = false,
            Icon = "<span class='menu-icon'><i class='fas fa-bell'></i></span>" },
    ];

    /// <summary>
    /// The performance report is a grantable menu page. The staff pay pages are the Admin's alone and shown to the studios
    /// that have the feature (GetMenus).
    /// </summary>
    private static Page[] ExecutionPages() =>
    [
        new Page { Id = (short)Pages.PersonnelPerformance, Title = "گزارش عملکرد پرسنل", Name = "PersonnelPerformance.aspx", Priority = 11, ShowOnMenu = false,
            Icon = "<span class='menu-icon'><i class='fas fa-user-check'></i></span>" },
        new Page { Id = (short)Pages.StaffPay, Title = "حقوق پرسنل", Name = "StaffPay.aspx", Priority = 12, ShowOnMenu = true,
            Icon = "<span class='menu-icon'><i class='fas fa-calculator'></i></span>" },
        new Page { Id = (short)Pages.StaffPayRates, Title = "نرخ‌های حقوق", Name = "StaffPayRates.aspx", Priority = 13, ShowOnMenu = true,
            Icon = "<span class='menu-icon'><i class='fas fa-percent'></i></span>" },
        new Page { Id = (short)Pages.CommissionSettlements, Title = "تسویه پورسانت", Name = "CommissionSettlements.aspx", Priority = 14, ShowOnMenu = false,
            Icon = "<span class='menu-icon'><i class='fas fa-money-check'></i></span>" },
    ];

    /// <summary>Customer 360 profile. Not a menu item: it opens from a customer name. Admin always; a secretary needs this grant.</summary>
    private static Page CustomerProfilePage() => new()
    {
        Id = (short)Pages.CustomerProfile,
        Title = "پرونده مشتری",
        Name = "CustomerProfile.aspx",
        Priority = 22,
        ShowOnMenu = false,
        Icon = "<span class='menu-icon'><i class='fas fa-id-card'></i></span>"
    };

    /// <summary>The studio's flows: «وقتی… آن‌وقت…». Admin always; anyone else once the page is granted to them.</summary>
    private static Page FlowsPage() => new()
    {
        Id = (short)Pages.Flows, Title = "روندها", Name = "Flows.aspx", Priority = 57, ShowOnMenu = true,
        Icon = "<span class='menu-icon'><i class='fas fa-project-diagram'></i></span>"
    };

    /// <summary>All management reports. Admin always; anyone else sees all of it once the page is granted to them.</summary>
    private static Page ManagementReportsPage() => new()
    {
        Id = (short)Pages.ManagementReports, Title = "گزارش‌های مدیریتی", Name = "ManagementReports.aspx", Priority = 56, ShowOnMenu = true,
        Icon = "<span class='menu-icon'><i class='fas fa-chart-bar'></i></span>"
    };

    /// <summary>Customer debtors and creditors (Finance &amp; Accounting menu). Id 37 follows the Survey block 30–36.</summary>
    private static Page CustomerBalancesPage() => new()
    {
        Id = 37,
        Title = "بدهکاران و بستانکاران",
        Name = "CustomerBalances.aspx",
        Priority = 55,
        ShowOnMenu = true,
        Icon = @"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Customer balances -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm1 15.5V19h-2v-1.52c-1.3-.25-2.4-1-2.9-2.1l1.8-.9c.3.7 1 1.2 1.9 1.2 1 0 1.7-.5 1.7-1.2 0-.8-.6-1.1-2-1.6-1.6-.6-3.2-1.2-3.2-3.1 0-1.4 1-2.5 2.7-2.9V5h2v1.4c1 .2 1.9.8 2.4 1.7l-1.7 1c-.3-.5-.8-.8-1.5-.8-.9 0-1.5.4-1.5 1 0 .7.6.9 1.9 1.4 1.8.7 3.3 1.3 3.3 3.3 0 1.5-1.1 2.6-2.9 3z' fill='black'/>
        </svg>
    </span>
</span>"
    };

    /// <summary>Customer-survey module pages (staff area). Ids 30–36 are reserved for Survey.</summary>
    private static Page[] SurveyPages() =>
    [
        SurveyPage(30, "داشبورد نظرسنجی", "SurveyDashboard.aspx", 120),
        SurveyPage(31, "پرسشنامه‌ها", "SurveyTemplates.aspx", 121),
        SurveyPage(32, "قوانین ارسال نظرسنجی", "SurveyRules.aspx", 122),
        SurveyPage(33, "پاسخ‌ها و پیگیری", "SurveyResponses.aspx", 123),
        SurveyPage(34, "گزارش‌های نظرسنجی", "SurveyReports.aspx", 124),
        SurveyPage(35, "تنظیمات نظرسنجی", "SurveySettings.aspx", 125),
        SurveyPage(36, "راهنمای نظرسنجی", "SurveyGuide.aspx", 126),
    ];

    private static Page SurveyPage(short id, string title, string name, int priority) => new()
    {
        Id = id,
        Title = title,
        Name = name,
        Priority = priority,
        ShowOnMenu = true,
        Icon = @"<span class='menu-icon'>
    <span class='svg-icon svg-icon-2'>
        <!-- Icon: Survey -->
        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>
            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>
        </svg>
    </span>
</span>"
    };
}
