namespace Studio.Application.Features.CustomerPanel;

// What a signed-in customer sees of their own family. Texts staff write for themselves (descriptions of appointments,
// invoices and payments, cancel reasons, void reasons, staff names) and the tags of the customer or project are left out on
// purpose: never add them here, not even for a field the page does not show.
// Money is in the studio's unit, whole numbers; dates are Jalali yyyy/MM/dd.

public class CustomerPanelDto
{
    public string CustomerName { get; set; }
    public string Currency { get; set; }
    /// <summary>What the family owes; 0 when nothing.</summary>
    public long Debt { get; set; }
    /// <summary>What the studio holds for the family (prepayment or credit); 0 when nothing.</summary>
    public long Credit { get; set; }
    /// <summary>There is a debt and the studio has an online gateway.</summary>
    public bool CanPayOnline { get; set; }
    /// <summary>There are photos, but the studio shows them only after the debt is settled. Nothing else about them is sent.</summary>
    public bool PhotosLocked { get; set; }
    public List<CustomerAppointmentDto> Appointments { get; set; } = [];
    public List<CustomerPanelProjectDto> Projects { get; set; } = [];
    public List<CustomerInvoiceDto> Invoices { get; set; } = [];
    public List<CustomerPaymentDto> Payments { get; set; } = [];
}

public class CustomerAppointmentDto
{
    public long Id { get; set; }
    public string Topic { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public string EndTime { get; set; }
    public string Branch { get; set; }
    public string Hall { get; set; }
    public string City { get; set; }
    public string Address { get; set; }
    /// <summary><see cref="CustomerAppointmentStates"/></summary>
    public string State { get; set; }
}

public static class CustomerAppointmentStates
{
    public const string Confirmed = "confirmed";
    /// <summary>The time is kept until the deposit is paid.</summary>
    public const string AwaitingDeposit = "awaitingDeposit";
    /// <summary>A booking of the website that staff have not checked yet.</summary>
    public const string AwaitingReview = "awaitingReview";
    public const string Past = "past";
    public const string Canceled = "canceled";

    public static bool IsUpcoming(string state) => state is Confirmed or AwaitingDeposit or AwaitingReview;
}

public class CustomerPanelProjectDto
{
    public long Id { get; set; }
    public string Code { get; set; }
    public string Title { get; set; }
    public string Status { get; set; }
    /// <summary><c>active</c> | <c>done</c> | <c>stopped</c></summary>
    public string State { get; set; }
    /// <summary>The last planned delivery, of the work still open or else of all of it, also after it has passed; empty when none is planned.</summary>
    public string DeliveryDate { get; set; }
    /// <summary>&gt; 0 left to pay, &lt; 0 prepaid.</summary>
    public long Balance { get; set; }
    /// <summary>Photos the customer can review (<c>CustomerPanel/Photos</c>).</summary>
    public int PhotoCount { get; set; }
    public List<CustomerProjectTimeDto> Times { get; set; } = [];
}

public class CustomerProjectTimeDto
{
    public string Date { get; set; }
    public string Time { get; set; }
    public string Branch { get; set; }
    public string Hall { get; set; }
}

public class CustomerInvoiceDto
{
    /// <summary>For the printable invoice (<c>r?invoice=</c>).</summary>
    public Guid Guid { get; set; }
    public string Number { get; set; }
    public string Date { get; set; }
    public string Project { get; set; }
    public long Payable { get; set; }
    public long Paid { get; set; }
    public long Balance { get; set; }
}

public class CustomerPaymentDto
{
    public string Date { get; set; }
    /// <summary><c>payment</c> | <c>deposit</c> | <c>refund</c></summary>
    public string Kind { get; set; }
    public string Method { get; set; }
    public string Project { get; set; }
    public long Amount { get; set; }
}
