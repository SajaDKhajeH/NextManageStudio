namespace Studio.Domain.Enums;

public enum Pages : short
{
    Dashboard = 1,
    Personnel = 2,
    Family = 3,
    ManageInvoice = 4,
    BasicData = 11,
    AddEditInvoice = 13,
    ManageProject = 15,
    DesignerSteps = 16,
    EditorSteps = 17,
    AlbumSteps = 21,
    CustomerBalances = 37,
    AlertCenter = 38,
    AlertSettings = 39,
    CustomerProfile = 40,
    PersonnelPerformance = 41,
    StaffPayRates = 42,
    StaffPay = 43,
    /// <summary>Never built; the row stays because permissions may point to it.</summary>
    CommissionSettlements = 44,
    ContractTemplateEditor = 45,
    InvoiceTemplateEditor = 46,
    SiteRequests = 47,
    SiteSettings = 48,
    /// <summary>Whoever is granted it sees every report, amounts of people included (owner's decision).</summary>
    ManagementReports = 49,
    /// <summary>Whoever is granted it builds the studio's flows.</summary>
    Flows = 50,
}
