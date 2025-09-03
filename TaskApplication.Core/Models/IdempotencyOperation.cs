namespace TaskApplication.Core.Models;

public class IdempotencyOperation
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string IdempotencyKey { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string RequestData { get; set; } = string.Empty;
    public string? ResponseData { get; set; }
    public bool IsCompleted { get; set; } = false;
    public bool IsProcessing { get; set; } = false;
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(24);
    public DateTime? CompletedAt { get; set; }
}
