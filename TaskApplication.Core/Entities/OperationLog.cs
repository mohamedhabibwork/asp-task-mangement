namespace TaskApplication.Core.Entities;

public class OperationLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string OperationId { get; set; } = string.Empty; // Idempotency key
    public string UserId { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty; // CREATE_TASK, UPDATE_TASK, etc.
    public string RequestData { get; set; } = string.Empty;
    public string? ResponseData { get; set; }
    public bool IsSuccessful { get; set; } = false;
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(24); // Cleanup after 24 hours
    
    // Navigation Properties
    public virtual ApplicationUser User { get; set; } = null!;
}
