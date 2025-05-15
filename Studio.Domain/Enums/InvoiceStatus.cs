namespace Studio.Domain.Enums;

public enum InvoiceStatus
{
    Incomplete = 1,
    WaitForAcceptCustomer = 2,
    WaitForPay = 3,
    ReadyToDesign = 4,
    Designing = 5,
    ReadyForPrint = 6,
    SendToPrintingHouse = 7,
    ReadyToDeliver = 8,
    DeliveredToCustomer = 9
}
