namespace Studio.Api.Authorization;

/// <summary>
/// What a support (impersonation) token may call, by <c>Controller.Action</c>. Every action is listed in exactly one
/// set (a unit test enforces it); one that is not listed is refused. The name covers every verb of the action, so a
/// controller that reads and writes under one name is classified as a write.
/// </summary>
public static class ImpersonationAccess
{
    /// <summary>Allowed in both modes.</summary>
    public static readonly IReadOnlySet<string> Read = Set("""
    Alert.Lookups Alert.Summary Alert.Workspace
    StaffDay.Get StaffPay.Export StaffPay.Month StaffPay.Rates
    SurveyInvitation.GetLink SurveyPublic.Get
    SiteStatus.Get
    SiteCatalog.Bootstrap SiteCatalog.Brand SiteCatalog.Calendar SiteCatalog.Halls SiteCatalog.Media SiteCatalog.Slots
    BasicData.AlbumSizes BasicData.AlbumTypes BasicData.ClipTypes BasicData.DiscoveryMethods
    BasicData.ExpenseTypes BasicData.FailedProjectReasons BasicData.FundAndBanks BasicData.Get
    BasicData.GetAlbumSteps BasicData.GetCancelScheduleReasons BasicData.GetCategories BasicData.GetDesignerSteps
    BasicData.GetEditorSteps BasicData.GetItems BasicData.GetSubItems BasicData.Halls BasicData.Hospitals
    BasicData.Locations BasicData.PayTypes BasicData.ProductGroups BasicData.ProjectEquipments
    BasicData.ProjectMaterials BasicData.ProjectTypes BasicData.TrackFailureReasons BasicData.TrackTypes
    Contract.Availability Contract.File Contract.ManualFields Contract.TemplatesForProject
    ContractTemplate.Download ContractTemplate.Fields ContractTemplate.Get ContractTemplate.List
    Cost.GetCost Cost.GetCosts Cost.Projects
    CustomerBalance.Customers CustomerBalance.Get CustomerBalance.Search
    CustomerBalance.Select
    CustomerPanel.Overview CustomerPanel.Photo CustomerPanel.Photos
    CustomerProfile.Access CustomerProfile.Get CustomerProfile.Section
    Dashboard.DayCounts Dashboard.DaySchedules Dashboard.GetScheduleFamilyInfo Dashboard.Halls
    Dashboard.Locations
    ExecutionPerformance.Detail ExecutionPerformance.Export ExecutionPerformance.Grid
    Family.FamilyFinancialInfo_For_TrackingModal Family.FamilyInfo_For_TrackingModal Family.GetAllFamilies
    Family.GetEvents Family.GetFamilies Family.GetFamily Family.GetFamilyNotification
    Flow.History Flow.Workspace
    Finance.AvailableCredit Finance.CustomerStatement Finance.InvoiceStatus Finance.PaymentContext
    Finance.ProjectSummary
    HealthCheck.Check
    Holiday.GetAll Holiday.Official
    Invoice.Get Invoice.GetForPrint Invoice.GetInvoices Invoice.InvoicesOfProject
    InvoiceChange.GetAll
    InvoiceTemplate.Fields InvoiceTemplate.Get InvoiceTemplate.Image InvoiceTemplate.PrintData
    LoginAudit.Logs LoginAudit.Summary
    Loyalty.Campaigns Loyalty.Dashboard Loyalty.EligibleReferrers Loyalty.Member Loyalty.Members
    Loyalty.Referrals Loyalty.Transactions
    MyDesk.Followups MyDesk.Week
    Notification.GetNotifications
    NotificationSchedule.GetNotificationSchedules NotificationSchedule.GetPreview
    NotificationTemplate.Get NotificationTemplate.GetAllForNotificationSchedule
    NotificationTemplate.GetProjectTypeTemplates NotificationTemplate.GetTemplates
    Onboarding.Status
    Pay.GetChequeHistory Pay.GetCheques Pay.GetPaymentBreakdown Pay.GetPayments Pay.PaymentsOfProject
    Permission.GetMenus Permission.GetPermissions
    PersonnelProfile.Get PersonnelProfile.Section
    Product.GetAllProducts Product.GetLastPriority Product.GetProduct Product.GetProducts
    Project.Get Project.GetAlbums Project.GetAllProjects Project.GetAllProjectsWithDetail
    Project.GetAppointmentProjectOptions Project.GetCheckList
    Project.GetLastProjectCode Project.GetLogs Project.GetPhotos Project.GetSms Project.GetVideos
    ProjectPhoto.Image ProjectPhoto.List ProjectReturn.History ProjectReturn.Mark ProjectReturn.OpenCorrections ProjectStatus.Get ProjectStatus.GetAllProjectStatuses ProjectStatus.GetProjectStatuses
    ProjectWorker.GetAlbumDesignerStepsWithDetail ProjectWorker.GetAllProjectsWithDetailForAlbumDesigner
    ProjectWorker.GetAllProjectsWithDetailForDesigner ProjectWorker.GetAllProjectsWithDetailForEditor
    ProjectWorker.GetAllWorkerDesc ProjectWorker.GetDesignerStepsWithDetail
    ProjectWorker.GetEditorStepsWithDetail ProjectWorker.GetDesignerTimes ProjectWorker.GetAlbumTimes ProjectWorker.GetEditorTimes
    ReleaseNote.Mode ReleaseNote.Published
    Help.Image Help.Page Help.Search Help.Toc
    Faq.List Faq.Search
    Report.Appointments Report.Export Report.Finance Report.Options Report.ProjectProfit Report.Projects Report.Rows
    Report.Staff Report.Summary
    Role.GetAllRoles
    Schedule.GetAllSchedules Schedule.GetScheduleDepositState
    SiteRequests.Count SiteRequests.Get SiteRequests.List SiteRequests.Sample SiteAdmin.Media
    Schedule.SchedulesOfProject
    Session.EndImpersonation Session.List Session.Logout Session.Options Session.RecentSignIns Session.Roles
    Setting.CustomerFastRegisterPriority Setting.DefaultDepositAmount Setting.Enamad Setting.Features
    Setting.FormDefaults Setting.IsToman Setting.LoyaltyClubEnabled Setting.MoneyUnit Setting.StudioName Setting.TaxPercent
    ShiftSchedule.GetMonthSchedule
    SurveyRule.GetAll
    SurveySetting.Get
    SupportTicket.Attachment SupportTicket.Config SupportTicket.Get SupportTicket.Mine SupportTicket.StaffGet
    SupportTicket.StaffReports SupportTicket.UnreadCount
    SurveyTemplate.GetAll SurveyTemplate.GetVersions
    SurveyWorkspace.Get
    Tag.GetAll Tag.GetAllForFamily Tag.GetAllForProject Tag.GetByFamily Tag.GetByProject
    TagGroup.Get TagGroup.GetAll
    Tenant.GetProjectTabs Tenant.GetTenantInfoForReport
    Track.ForGrid Track.ManageGrid Track.MyFollowupsForCurrentUser Track.OpenTrackList_ByFamilyId
    Track.TrackDetailInfo_ForEdit Track.TrackDetail_ByTrackId
    TwoFactor.Status
    User.GetAlbumSteps User.GetAllCranes User.GetAllDesigners
    User.GetByRole User.GetAllDesignSupervisors User.GetAllEditorSupervisors User.GetAllEditors User.GetAllHelishots User.GetAllPhotographers
    User.GetAllSecretaries User.GetAllUsers User.GetAllUsersForFamilyFilter User.GetAllUsersWithRole
    User.GetAllVideographers User.GetDesignerSteps User.GetEditorSteps User.GetInvoiceCreators
    User.GetProjectStatuses User.GetProjectTypes User.GetUser User.GetUsers
    """);

    /// <summary>Allowed only when the support session was started with "allow changes".</summary>
    public static readonly IReadOnlySet<string> Write = Set("""
    Alert.Action Alert.SaveRule Alert.SaveSettings
   
    BasicData.Create BasicData.CreateSubItems BasicData.Delete BasicData.Update BasicData.UpdateDesc
    Contract.Render
    ContractTemplate.Analyze ContractTemplate.Save ContractTemplate.SetActive
    Cost.Create Cost.Delete Cost.Update
    CustomerBalance.PreviewDebtSms CustomerBalance.Refund CustomerBalance.SendDebtSms
    Family.CreateFamilyWithDetails Family.Delete Family.UpdateFamilyWithDetails
    Flow.Delete Flow.Save Flow.SetEnabled
    Finance.ApplyCredit Finance.RefundCredit
    Holiday.Create Holiday.Delete
    Invoice.Create Invoice.Delete Invoice.Update
    InvoiceTemplate.Delete InvoiceTemplate.Save
    Loyalty.AdjustBalance Loyalty.CreateCampaign Loyalty.SetCampaignActive Loyalty.Settings
    Notification.Create Notification.CreateGeneral Notification.Delete Notification.RetrySend
    NotificationSchedule.Delete NotificationSchedule.SendNow
    NotificationTemplate.SaveProjectTypeTemplates NotificationTemplate.Update NotificationTemplate.UpdateText
    Onboarding.StopAutoOpen
    Pay.ChangeChequeStatus Pay.Create Pay.CreateChequeBatch Pay.Delete Pay.DeleteCheque Pay.UpdateCheque
    Product.Create Product.Delete Product.Update
    Project.AttachScheduleToProject Project.ChangeStatus Project.Create
    Project.CreateGroupedProjectsForDaySchedules Project.CreateLog Project.CreateProjectsForDaySchedules
    Project.Delete Project.Failed Project.PrepareStatusTransition
    Project.SendRulesSms Project.SendSms Project.SetCheckListDone Project.Update
    ProjectRules.Create
    ProjectPhoto.Delete ProjectPhoto.Upload ProjectReturn.Corrected ProjectStatus.Create ProjectStatus.Delete ProjectStatus.Update
    ProjectWorker.AlbumDesignerSetCheckListDone ProjectWorker.ChangeAlbumStep ProjectWorker.ChangeDesignerStep
    ProjectWorker.ChangeEditorStep ProjectWorker.CreateWorkerDesc ProjectWorker.DesignerSetCheckListDone
    ProjectWorker.EditorSetCheckListDone ProjectWorker.SetDesignerWorkDone ProjectWorker.SetAlbumWorkDone ProjectWorker.SetEditorWorkDone
    StaffPay.RemoveRule StaffPay.RemoveSalary StaffPay.SaveRule StaffPay.SaveSalary StaffPay.SaveSettings
    StaffPay.SetAmount StaffPay.SetQuantity StaffPay.SetSalaryRole
    MyDesk.CompleteFollowup
    Schedule.Cancel Schedule.CancelScheduleDepositNotif Schedule.Create Schedule.Delete Schedule.Update
    Setting.StudioSettings Setting.WorkingHours
    ShiftSchedule.SaveMonthSchedule
    ShortUrl.Click
   
    SurveyInvitation.Approve SurveyPublic.Submit SurveyRule.Save
    SurveySetting.Save
    SurveyTemplate.Publish SurveyTemplate.SaveDraft SurveyTemplate.SetActive
    Tag.AssignToFamily Tag.AssignToProject Tag.Create Tag.Delete Tag.UnassignFromFamily Tag.UnassignFromProject
    Tag.Update
    TagGroup.Create TagGroup.Delete TagGroup.Update
    Track.CreateTrack Track.CreateTrackDetail Track.EditTrackDetail Track.FinishedTrack Track.ManageDelete
    Track.TrackDelete Track.TrackDetailDelete
    Upload.CreateDesignerPhotoForProject Upload.CreateForProject
    User.Update
    """);

    /// <summary>Names in <see cref="Write"/> whose GET only reads: that verb is allowed in both modes.</summary>
    public static readonly IReadOnlySet<string> ReadByGet = Set("""
        Loyalty.Settings Setting.StudioSettings Setting.WorkingHours
    """);

    /// <summary>Never: credentials, sessions, roles and permissions, exports of the studio's data, payment gateways.</summary>
    public static readonly IReadOnlySet<string> Blocked = Set("""
    Authentication.ChangePassword Authentication.ConfirmTwoFactorByTicket Authentication.GenerateCaptcha
    Authentication.Login Authentication.ResetPasswordByOTP Authentication.SelectRole
    Authentication.SendCustomerOTP Authentication.SendResetPasswordOTP Authentication.SetupTwoFactorByTicket
    Authentication.ValidateCaptcha Authentication.VerifyOTP Authentication.VerifyTwoFactor
    DataPermission.AssignAlbumSteps DataPermission.AssignDesignerSteps DataPermission.AssignEditorSteps
    DataPermission.AssignProjectStatus DataPermission.AssignProjectTypes
    CustomerPanel.Logout CustomerPanel.PhotoDecisions
    PaymentGateway.Create PaymentGateway.CreateCustomerPayment PaymentGateway.Result
    Permission.CreatePermission
    Faq.Ask Faq.DeleteCategory Faq.DeleteItem Faq.Manage Faq.ReorderCategories Faq.ReorderItems Faq.SaveCategory Faq.SaveItem
    Help.AdminList Help.Editor Help.Export Help.Import Help.Publish Help.Reorder Help.Restore Help.SaveDraft Help.UploadImage
    ReleaseNote.Create ReleaseNote.Export ReleaseNote.Item ReleaseNote.Manage ReleaseNote.SetStatus
    ReleaseNote.Sync
    SiteBooking.Hold SiteBooking.ReleaseHold SiteBooking.Submit SitePayment.PaymentResult SitePayment.Start SiteOtp.Captcha SiteOtp.Send SiteOtp.Verify
    SiteAdmin.BankAccount SiteAdmin.BankAccountChanges SiteAdmin.BankAccounts SiteAdmin.PaymentSettings SiteAdmin.SaveBankAccount
    SiteAdmin.SavePaymentMode SiteAdmin.SaveSettings SiteAdmin.Settings SiteAdmin.SetEnabled SiteAdmin.SmsSettings SiteAdmin.SaveSmsSettings
    SiteAdmin.Catalog SiteAdmin.DeleteMedia SiteAdmin.SaveHallTopic SiteAdmin.SaveLocation SiteAdmin.SavePattern SiteAdmin.SaveTopic SiteAdmin.UploadMedia
    SiteRequests.Approve SiteRequests.Reject SiteRequests.Resolve SiteRequests.Receipt
    Role.Assign PlatformRole.Delete PlatformRole.List PlatformRole.OfTenant PlatformRole.Save PlatformRole.SetForTenant PlatformRole.SetTeamForTenant
    SupportTicket.Create SupportTicket.Manage SupportTicket.ManageAttachment SupportTicket.ManageGet
    SupportTicket.NotificationSetting SupportTicket.SaveNotificationSetting SupportTicket.SetStatus
    SupportTicket.TestNotification SupportTicket.MarkRead SupportTicket.ManageReply SupportTicket.Reply
    Session.ExchangeImpersonation Session.Refresh Session.Revoke Session.RevokeAll Session.SwitchRole
    Tenant.ConvertMoney Tenant.Create Tenant.ExportData Tenant.GetById Tenant.GetFeatures Tenant.GetLegacyPasswords Tenant.GetMoneyConversion Tenant.GetStorage Tenant.SaveStorage Tenant.GetTenants
    Tenant.GetUsers Tenant.ResetUserTwoFactor Tenant.SetFeature Tenant.SetUserPassword Tenant.StartImpersonation
    Tenant.Update
    TwoFactor.Confirm TwoFactor.Disable TwoFactor.RegenerateRecoveryCodes TwoFactor.Reset TwoFactor.Setup
    User.Create User.Delete
    """);

    public static bool IsAllowed(string action, bool allowWrite, bool isGet = false)
        => Read.Contains(action) || (isGet && ReadByGet.Contains(action)) || (allowWrite && Write.Contains(action));

    private static HashSet<string> Set(string names)
        => names.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
}
