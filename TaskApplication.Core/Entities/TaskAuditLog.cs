namespace TaskApplication.Core.Entities;

public class TaskAuditLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string TaskId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty; // CREATE, UPDATE, DELETE, STATUS_CHANGE
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? AdditionalData { get; set; }
    public string? CorrelationId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    // Navigation Properties
    public virtual TaskEntity Task { get; set; } = null!;
    public virtual ApplicationUser User { get; set; } = null!;
}
