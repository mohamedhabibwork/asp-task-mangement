using System.Linq.Expressions;
using TaskApplication.Core.Entities;

namespace TaskApplication.Core.Specifications;

public class TasksByUserSpecification : BaseSpecification<TaskEntity>
{
    public TasksByUserSpecification(string userId) 
        : base(t => t.UserId == userId)
    {
        AddInclude(t => t.User);
        AddInclude(t => t.AuditLogs);
        ApplyOrderByDescending(t => t.CreatedAt);
    }
}

public class TasksByUserAndStatusSpecification : BaseSpecification<TaskEntity>
{
    public TasksByUserAndStatusSpecification(string userId, bool isCompleted) 
        : base(t => t.UserId == userId && t.IsCompleted == isCompleted)
    {
        AddInclude(t => t.User);
        ApplyOrderByDescending(t => t.CreatedAt);
    }
}

public class TasksByUserAndPrioritySpecification : BaseSpecification<TaskEntity>
{
    public TasksByUserAndPrioritySpecification(string userId, TaskPriority priority) 
        : base(t => t.UserId == userId && t.Priority == priority)
    {
        AddInclude(t => t.User);
        ApplyOrderByDescending(t => t.Priority);
    }
}

public class TasksSearchSpecification : BaseSpecification<TaskEntity>
{
    public TasksSearchSpecification(string userId, string searchTerm) 
        : base(t => t.UserId == userId && 
                   (t.Title.Contains(searchTerm) || t.Description.Contains(searchTerm)))
    {
        AddInclude(t => t.User);
        ApplyOrderByDescending(t => t.CreatedAt);
    }
}

public class TasksDueSoonSpecification : BaseSpecification<TaskEntity>
{
    public TasksDueSoonSpecification(string userId, DateTime dueDate) 
        : base(t => t.UserId == userId && 
                   t.DueDate.HasValue && 
                   t.DueDate.Value <= dueDate &&
                   !t.IsCompleted)
    {
        AddInclude(t => t.User);
        ApplyOrderBy(t => t.DueDate!);
    }
}

public class TasksWithPaginationSpecification : BaseSpecification<TaskEntity>
{
    public TasksWithPaginationSpecification(string userId, int skip, int take, 
        bool? isCompleted = null, TaskPriority? priority = null, string? searchTerm = null)
        : base(BuildCriteria(userId, isCompleted, priority, searchTerm))
    {
        AddInclude(t => t.User);
        ApplyPaging(skip, take);
        ApplyOrderByDescending(t => t.CreatedAt);
    }

    private static Expression<Func<TaskEntity, bool>> BuildCriteria(string userId, 
        bool? isCompleted, TaskPriority? priority, string? searchTerm)
    {
        Expression<Func<TaskEntity, bool>> criteria = t => t.UserId == userId;

        if (isCompleted.HasValue)
        {
            var completedFilter = isCompleted.Value;
            criteria = t => t.UserId == userId && t.IsCompleted == completedFilter;
        }

        if (priority.HasValue)
        {
            var priorityFilter = priority.Value;
            if (isCompleted.HasValue)
            {
                var completedFilter = isCompleted.Value;
                criteria = t => t.UserId == userId && t.IsCompleted == completedFilter && t.Priority == priorityFilter;
            }
            else
            {
                criteria = t => t.UserId == userId && t.Priority == priorityFilter;
            }
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            if (isCompleted.HasValue && priority.HasValue)
            {
                var completedFilter = isCompleted.Value;
                var priorityFilter = priority.Value;
                criteria = t => t.UserId == userId && 
                               t.IsCompleted == completedFilter && 
                               t.Priority == priorityFilter &&
                               (t.Title.Contains(searchTerm) || t.Description.Contains(searchTerm));
            }
            else if (isCompleted.HasValue)
            {
                var completedFilter = isCompleted.Value;
                criteria = t => t.UserId == userId && 
                               t.IsCompleted == completedFilter &&
                               (t.Title.Contains(searchTerm) || t.Description.Contains(searchTerm));
            }
            else if (priority.HasValue)
            {
                var priorityFilter = priority.Value;
                criteria = t => t.UserId == userId && 
                               t.Priority == priorityFilter &&
                               (t.Title.Contains(searchTerm) || t.Description.Contains(searchTerm));
            }
            else
            {
                criteria = t => t.UserId == userId &&
                               (t.Title.Contains(searchTerm) || t.Description.Contains(searchTerm));
            }
        }

        return criteria;
    }
}
