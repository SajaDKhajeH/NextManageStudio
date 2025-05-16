namespace Studio.Application.Features.InvoiceStatuses.Queries.GetStatuses
{
    public class GetStatusesDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int Priority { get; set; }
        public bool Active { get; set; }
        public bool IsRemovable { get; set; }
    }
}
