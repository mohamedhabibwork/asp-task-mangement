using TaskApplication.Core.Entities;
using TaskApplication.Core.Models;

namespace TaskApplication.Core.Interfaces;

public interface ITaskService
{
    Task<TaskEntity> CreateTaskAsync(string userId, string title, string description, TaskPriority priority = TaskPriority.Medium, DateTime? dueDate = null, CancellationToken cancellationToken = default);
    Task<TaskEntity?> GetTaskByIdAsync(string taskId, string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TaskEntity>> GetTasksByUserIdAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default);
    Task<int> GetTasksCountAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default);
    Task<TaskEntity> UpdateTaskAsync(string taskId, string userId, string title, string description, TaskPriority priority, DateTime? dueDate, CancellationToken cancellationToken = default);
    Task<TaskEntity> ToggleTaskStatusAsync(string taskId, string userId, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(string taskId, string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TaskEntity>> SearchTasksAsync(string userId, string searchTerm, CancellationToken cancellationToken = default);
    Task<Dictionary<string, object>> GetTaskStatisticsAsync(string userId, CancellationToken cancellationToken = default);
}
