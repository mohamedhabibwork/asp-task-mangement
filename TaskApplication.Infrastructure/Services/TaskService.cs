using TaskApplication.Core.Entities;
using TaskApplication.Core.Interfaces;
using TaskApplication.Core.Models;
using TaskApplication.Core.Specifications;

namespace TaskApplication.Infrastructure.Services;

public class TaskService : ITaskService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;

    public TaskService(IUnitOfWork unitOfWork, IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _auditService = auditService;
    }

    public async Task<TaskEntity> CreateTaskAsync(string userId, string title, string description, TaskPriority priority = TaskPriority.Medium, DateTime? dueDate = null, CancellationToken cancellationToken = default)
    {
        var task = new TaskEntity
        {
            Title = title,
            Description = description,
            Priority = priority,
            DueDate = dueDate,
            UserId = userId
        };

        var createdTask = await _unitOfWork.Tasks.AddAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Log the creation
        await _auditService.LogTaskActionAsync(
            createdTask.Id,
            userId,
            "CREATE",
            null,
            $"Title: {title}, Priority: {priority}",
            "Task created",
            cancellationToken: cancellationToken);

        return createdTask;
    }

    public async Task<TaskEntity?> GetTaskByIdAsync(string taskId, string userId, CancellationToken cancellationToken = default)
    {
        var task = await _unitOfWork.Tasks.GetByIdAsync(taskId, cancellationToken);
        
        if (task == null || task.UserId != userId)
            return null;

        return task;
    }

    public async Task<IEnumerable<TaskEntity>> GetTasksByUserIdAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default)
    {
        if (queryParams == null)
        {
            var spec = new TasksByUserSpecification(userId);
            return await _unitOfWork.Tasks.ListAsync(spec, cancellationToken);
        }

        var paginationSpec = new TasksWithPaginationSpecification(
            userId, 
            queryParams.Skip, 
            queryParams.Take, 
            queryParams.IsCompleted, 
            queryParams.Priority, 
            queryParams.SearchTerm);

        return await _unitOfWork.Tasks.ListAsync(paginationSpec, cancellationToken);
    }

    public async Task<int> GetTasksCountAsync(string userId, TaskQueryParams? queryParams = null, CancellationToken cancellationToken = default)
    {
        if (queryParams == null)
        {
            var spec = new TasksByUserSpecification(userId);
            return await _unitOfWork.Tasks.CountAsync(spec, cancellationToken);
        }

        var countSpec = new TasksWithPaginationSpecification(
            userId, 
            0, 
            int.MaxValue, 
            queryParams.IsCompleted, 
            queryParams.Priority, 
            queryParams.SearchTerm);

        return await _unitOfWork.Tasks.CountAsync(countSpec, cancellationToken);
    }

    public async Task<TaskEntity> UpdateTaskAsync(string taskId, string userId, string title, string description, TaskPriority priority, DateTime? dueDate, CancellationToken cancellationToken = default)
    {
        var existingTask = await _unitOfWork.Tasks.GetByIdAsync(taskId, cancellationToken);
        
        if (existingTask == null)
            throw new ArgumentException("Task not found", nameof(taskId));
            
        if (existingTask.UserId != userId)
            throw new UnauthorizedAccessException("User does not have permission to update this task");

        var oldValues = $"Title: {existingTask.Title}, Description: {existingTask.Description}, Priority: {existingTask.Priority}, DueDate: {existingTask.DueDate}";

        existingTask.Title = title;
        existingTask.Description = description;
        existingTask.Priority = priority;
        existingTask.DueDate = dueDate;
        existingTask.Version++;

        var updatedTask = await _unitOfWork.Tasks.UpdateAsync(existingTask, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var newValues = $"Title: {title}, Description: {description}, Priority: {priority}, DueDate: {dueDate}";

        // Log the update
        await _auditService.LogTaskActionAsync(
            taskId,
            userId,
            "UPDATE",
            oldValues,
            newValues,
            "Task updated",
            cancellationToken: cancellationToken);

        return updatedTask;
    }

    public async Task<TaskEntity> ToggleTaskStatusAsync(string taskId, string userId, CancellationToken cancellationToken = default)
    {
        var existingTask = await _unitOfWork.Tasks.GetByIdAsync(taskId, cancellationToken);
        
        if (existingTask == null)
            throw new ArgumentException("Task not found", nameof(taskId));
            
        if (existingTask.UserId != userId)
            throw new UnauthorizedAccessException("User does not have permission to update this task");

        var oldStatus = existingTask.IsCompleted ? "Completed" : "Incomplete";
        
        existingTask.IsCompleted = !existingTask.IsCompleted;
        existingTask.CompletedAt = existingTask.IsCompleted ? DateTime.UtcNow : null;
        existingTask.Version++;

        var updatedTask = await _unitOfWork.Tasks.UpdateAsync(existingTask, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var newStatus = existingTask.IsCompleted ? "Completed" : "Incomplete";

        // Log the status change
        await _auditService.LogTaskActionAsync(
            taskId,
            userId,
            "STATUS_TOGGLE",
            $"Status: {oldStatus}",
            $"Status: {newStatus}",
            $"Task status changed from {oldStatus} to {newStatus}",
            cancellationToken: cancellationToken);

        return updatedTask;
    }

    public async Task DeleteTaskAsync(string taskId, string userId, CancellationToken cancellationToken = default)
    {
        var existingTask = await _unitOfWork.Tasks.GetByIdAsync(taskId, cancellationToken);
        
        if (existingTask == null)
            throw new ArgumentException("Task not found", nameof(taskId));
            
        if (existingTask.UserId != userId)
            throw new UnauthorizedAccessException("User does not have permission to delete this task");

        var taskData = $"Title: {existingTask.Title}, Priority: {existingTask.Priority}";

        await _unitOfWork.Tasks.SoftDeleteAsync(existingTask, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Log the deletion
        await _auditService.LogTaskActionAsync(
            taskId,
            userId,
            "DELETE",
            taskData,
            null,
            "Task deleted",
            cancellationToken: cancellationToken);
    }

    public async Task<IEnumerable<TaskEntity>> SearchTasksAsync(string userId, string searchTerm, CancellationToken cancellationToken = default)
    {
        var spec = new TasksSearchSpecification(userId, searchTerm);
        return await _unitOfWork.Tasks.ListAsync(spec, cancellationToken);
    }

    public async Task<Dictionary<string, object>> GetTaskStatisticsAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Tasks.GetTaskStatisticsAsync(userId, cancellationToken);
    }
}
