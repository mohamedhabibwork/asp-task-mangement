using TaskApplication.Core.Entities;
using TaskApplication.Core.Models;

namespace TaskApplication.Core.Interfaces;

public interface ITaskRepository : IRepository<TaskEntity>
{
    Task<IEnumerable<TaskEntity>> GetTasksByUserIdAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default);
    Task<int> GetTasksCountByUserIdAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default);
    Task<IEnumerable<TaskEntity>> SearchTasksAsync(string userId, string searchTerm, CancellationToken cancellationToken = default);
    Task<IEnumerable<TaskEntity>> GetTasksByStatusAsync(string userId, bool isCompleted, CancellationToken cancellationToken = default);
    Task<IEnumerable<TaskEntity>> GetTasksByPriorityAsync(string userId, TaskPriority priority, CancellationToken cancellationToken = default);
    Task<IEnumerable<TaskEntity>> GetTasksDueSoonAsync(string userId, DateTime dueDate, CancellationToken cancellationToken = default);
    Task<Dictionary<string, object>> GetTaskStatisticsAsync(string userId, CancellationToken cancellationToken = default);
}
