using Studio.Domain.Entities.Invoices;

namespace Studio.Domain.Entities.Projects;

public class Project : BaseEntity<Guid>
{
    public string Title { get; set; }
    public Guid ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
    public string StartDate { get; set; }
    public DateTime StartDateMiladi { get; set; }
    public string EndDate { get; set; }
    public DateTime EndDateMiladi { get; set; }
    public Guid FamilyId { get; set; }
    public Family Family { get; set; }
    public Guid? DesginerId { get; set; }
    public User Designer { get; set; }
    public Guid? EditorId { get; set; }
    public User Editor { get; set; }
    public Guid StatusId { get; set; }
    public ProjectStatus Status { get; set; }
    //public Guid ProjectTypeId { get; set; }
    public ICollection<ProjectExpense> Personnels { get; set; }
    public ICollection<ProjectExpense> Materials { get; set; }
    public ICollection<ProjectExpense> Locations { get; set; }
    public ICollection<ProjectFile> Pictures { get; set; }
    public ICollection<ProjectFile> Videos { get; set; }
    public ICollection<ProjectCheckListItem> CheckList { get; set; }
    public ICollection<Invoice> Invoices { get; set; }
    public bool IsForce { get; set; }
    public string PicturesDirectory { get; set; }
    public string VideosDirectory { get; set; }
    public ICollection<Schedule> Schedules { get; set; }
}
