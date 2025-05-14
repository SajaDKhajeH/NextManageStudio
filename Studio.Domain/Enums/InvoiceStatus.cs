namespace Studio.Domain.Enums;

public enum InvoiceStatus
{
    Incomplete = 1,
    WaitForAcceptCustomer = 2,
    WaitForPay = 3,
    ReadyToDesign = 4,
    Designing = 5,
    SendToPrintingHouse = 6,
    ReadyToDeliver = 7,
    DeliveredToCustomer = 8
}
