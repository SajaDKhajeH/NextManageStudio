namespace Studio.Domain.Entities.Projects;

public class ProjectAcceptedRule : BaseEntity
{
    public ProjectAcceptedRule(long customerId, long projectId, long projectTypeId, string acceptedDesc,
        long createdById)
    {
        CustomerId = customerId;
        ProjectId = projectId;
        ProjectTypeId = projectTypeId;
        AcceptedDesc = acceptedDesc;
        CreatedById = createdById;
    }

    public long CustomerId { get; set; }
    public Person Customer { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public long ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
    public string AcceptedDesc { get; set; }
}