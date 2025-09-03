using TaskApplication.Core.Entities;

namespace TaskApplication.Server.DTOs.Tasks;

public class TaskDto
{
    public string Id { get; set; } = string.Empty;
    
    public string Title { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    public bool IsCompleted { get; set; }
    
    public DateTime? CompletedAt { get; set; }
    
    public TaskPriority Priority { get; set; }
    
    public DateTime? DueDate { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
    
    public int Version { get; set; }
    
    public string UserId { get; set; } = string.Empty;
}
