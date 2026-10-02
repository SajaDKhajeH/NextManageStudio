namespace Studio.Domain.Entities.Projects;

/// <summary>
/// Stores customer reactions (approval/rejection) for project files
/// </summary>
public class CustomerFileReaction : BaseEntity
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }

    public long ProjectPhotoId { get; set; }
    public ProjectPhoto ProjectPhoto { get; set; }

    public long CustomerId { get; set; }
    public Person Customer { get; set; }
    
    /// <summary>
    /// True = Approved, False = Rejected
    /// </summary>
    public bool IsApproved { get; set; }
    
    /// <summary>
    /// Rejection reason (only when IsApproved = false)
    /// </summary>
    public string RejectionReason { get; set; }
    
    /// <summary>
    /// Customer's overall note for the project
    /// </summary>
    public string OverallNote { get; set; }
    
    /// <summary>
    /// Time when reaction was submitted
    /// </summary>
    public DateTime ReactionTime { get; set; }
}
