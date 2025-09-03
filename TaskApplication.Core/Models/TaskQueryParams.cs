using TaskApplication.Core.Entities;

namespace TaskApplication.Core.Models;

public class TaskQueryParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SearchTerm { get; set; }
    public bool? IsCompleted { get; set; }
    public TaskPriority? Priority { get; set; }
    public DateTime? DueDateFrom { get; set; }
    public DateTime? DueDateTo { get; set; }
    public string SortBy { get; set; } = "CreatedAt";
    public string SortDirection { get; set; } = "desc"; // asc or desc
    
    public int Skip => (PageNumber - 1) * PageSize;
    public int Take => PageSize;
}
