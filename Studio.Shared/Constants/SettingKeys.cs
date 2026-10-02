namespace Studio.Shared.Constants;

public static class SettingKeys
{
    public const string CustomerFastRegisterPriority = "CustomerFastRegisterPriority";
    public const string DefaultDepositAmount = "DefaultDepositAmount";
    public const string IsToman = "IsToman";
    public const string PriceUnit = "PriceUnit";
    public const string TaxPercent = "TaxPercent";
    public const string StudioName = "StudioName";
    public const string MinimumPaymentPercentageReadyToDesign = "MinimumPaymentPercentageReadyToDesign";
    public const string KavenegarApiKey = "KavenegarApiKey";
    public const string KavenegarSender = "KavenegarSender";
    public const string MerchentCode = "MerchentCode";

    public const string FTPHost = "FTPHost";
    public const string FTPUsername = "FTPUsername";
    public const string FTPPassword = "FTPPassword";
    public const string FTPUrl = "FTPUrl";
    public const string FTPCapacity = "FTPCapacity";

    public const string Novin_CorporationPin = "Novin_CorporationPin";
    public const string Novin_TerminalId = "Novin_TerminalId";

    public const string PaymentGatewayName = "PaymentGatewayName";

    public const string UiConfig = "ui_config";

    public const string WorkStartTime = "WorkStartTime";
    public const string WorkEndTime = "WorkEndTime";
    public const string SlotIntervalMinutes = "SlotIntervalMinutes";

    public class JsonKeys
    {
        public class FastRegister
        {
            public const string Child = "child";
            public const string Father = "father";
            public const string Mother = "mother";
        }
    }
}
