namespace Studio.Domain.Extentions;

public static class PayRegardsExtensions
{
    public static string ToPersian(this PayRegards regard)
    {
        return regard switch
        {
            PayRegards.CustomerPay => "پرداخت مشتری",
            PayRegards.InvoicePrice => "مبلغ فاکتور",
            PayRegards.InvoiceDiscount => "تخفیف فاکتور",
            PayRegards.ScheduleDeposit => "بیعانه نوبت",
            PayRegards.CreditRefund => "برگشت اعتبار به مشتری",
            _ => "نامشخص"
        };
    }
}