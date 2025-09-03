using Microsoft.EntityFrameworkCore;
using TaskApplication.Core.Entities;
using TaskApplication.Core.Interfaces;
using TaskApplication.Core.Models;
using TaskApplication.Infrastructure.Data;

namespace TaskApplication.Infrastructure.Repositories;

public class TaskRepository : GenericRepository<TaskEntity>, ITaskRepository
{
    public TaskRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<TaskEntity>> GetTasksByUserIdAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(t => t.UserId == userId);

        if (queryParams != null)
        {
            query = ApplyFilters(query, queryParams);
            query = ApplySorting(query, queryParams);

            if (queryParams.PageSize > 0)
            {
                query = query.Skip(queryParams.Skip).Take(queryParams.Take);
            }
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<int> GetTasksCountByUserIdAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(t => t.UserId == userId);

        if (queryParams != null)
        {
            query = ApplyFilters(query, queryParams);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<IEnumerable<TaskEntity>> SearchTasksAsync(string userId, string searchTerm, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(t => t.UserId == userId && 
                       (t.Title.Contains(searchTerm) || t.Description.Contains(searchTerm)))
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TaskEntity>> GetTasksByStatusAsync(string userId, bool isCompleted, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(t => t.UserId == userId && t.IsCompleted == isCompleted)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TaskEntity>> GetTasksByPriorityAsync(string userId, TaskPriority priority, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(t => t.UserId == userId && t.Priority == priority)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TaskEntity>> GetTasksDueSoonAsync(string userId, DateTime dueDate, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(t => t.UserId == userId && 
                       t.DueDate.HasValue && 
                       t.DueDate.Value <= dueDate &&
                       !t.IsCompleted)
            .OrderBy(t => t.DueDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<string, object>> GetTaskStatisticsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var tasks = await _dbSet
            .Where(t => t.UserId == userId)
            .ToListAsync(cancellationToken);

        var stats = new Dictionary<string, object>
        {
            ["TotalTasks"] = tasks.Count,
            ["CompletedTasks"] = tasks.Count(t => t.IsCompleted),
            ["PendingTasks"] = tasks.Count(t => !t.IsCompleted),
            ["OverdueTasks"] = tasks.Count(t => !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value < DateTime.UtcNow),
            ["TasksByPriority"] = tasks.GroupBy(t => t.Priority)
                .ToDictionary(g => g.Key.ToString(), g => g.Count()),
            ["CompletionRate"] = tasks.Count > 0 ? Math.Round((double)tasks.Count(t => t.IsCompleted) / tasks.Count * 100, 2) : 0
        };

        return stats;
    }

    private IQueryable<TaskEntity> ApplyFilters(IQueryable<TaskEntity> query, TaskQueryParams queryParams)
    {
        if (!string.IsNullOrEmpty(queryParams.SearchTerm))
        {
            query = query.Where(t => t.Title.Contains(queryParams.SearchTerm) || 
                                   t.Description.Contains(queryParams.SearchTerm));
        }

        if (queryParams.IsCompleted.HasValue)
        {
            query = query.Where(t => t.IsCompleted == queryParams.IsCompleted.Value);
        }

        if (queryParams.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == queryParams.Priority.Value);
        }

        if (queryParams.DueDateFrom.HasValue)
        {
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value >= queryParams.DueDateFrom.Value);
        }

        if (queryParams.DueDateTo.HasValue)
        {
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value <= queryParams.DueDateTo.Value);
        }

        return query;
    }

    private IQueryable<TaskEntity> ApplySorting(IQueryable<TaskEntity> query, TaskQueryParams queryParams)
    {
        var sortBy = queryParams.SortBy?.ToLower() ?? "createdat";
        var sortDirection = queryParams.SortDirection?.ToLower() ?? "desc";

        query = sortBy switch
        {
            "title" => sortDirection == "asc" ? query.OrderBy(t => t.Title) : query.OrderByDescending(t => t.Title),
            "priority" => sortDirection == "asc" ? query.OrderBy(t => t.Priority) : query.OrderByDescending(t => t.Priority),
            "duedate" => sortDirection == "asc" ? query.OrderBy(t => t.DueDate) : query.OrderByDescending(t => t.DueDate),
            "iscompleted" => sortDirection == "asc" ? query.OrderBy(t => t.IsCompleted) : query.OrderByDescending(t => t.IsCompleted),
            "updatedat" => sortDirection == "asc" ? query.OrderBy(t => t.UpdatedAt) : query.OrderByDescending(t => t.UpdatedAt),
            _ => sortDirection == "asc" ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        return query;
    }
}
