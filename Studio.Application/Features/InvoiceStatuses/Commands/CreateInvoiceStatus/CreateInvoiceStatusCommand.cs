namespace Studio.Application.Features.InvoiceStatuses.Commands.CreateInvoiceStatus;

public class CreateInvoiceStatusCommand : IRequest<Result<int>>
{
    public string Title { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
    public string NotificationTemplate { get; set; }
    public bool IsRemovable { get; set; }
    public bool IsEditable { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
}
