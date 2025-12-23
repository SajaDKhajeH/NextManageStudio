namespace Studio.Domain.Entities.Projects;

public class ProjectAcceptedRule : BaseEntity
{
    public ProjectAcceptedRule(long customerId, long projectTypeId, string acceptedDesc,
        long createdById)
    {
        CustomerId = customerId;
        ProjectTypeId = projectTypeId;
        AcceptedDesc = acceptedDesc;
        CreatedById = createdById;
    }

    public long CustomerId { get; set; }
    public Person Customer { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public long ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }
    public string AcceptedDesc { get; set; }
}