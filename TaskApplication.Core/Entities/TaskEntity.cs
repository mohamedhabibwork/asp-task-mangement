namespace TaskApplication.Core.Entities;

public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public class TaskEntity : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsCompleted { get; set; } = false;
    public DateTime? CompletedAt { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueDate { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    
    // Navigation Properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual ICollection<TaskAuditLog> AuditLogs { get; set; } = new List<TaskAuditLog>();
}
