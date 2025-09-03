namespace TaskApplication.Core.Interfaces;

public interface IAuditService
{
    Task LogTaskActionAsync(string taskId, string userId, string action, string? oldValues, string? newValues, string description, string? additionalData = null, string? correlationId = null, CancellationToken cancellationToken = default);
    Task LogOperationAsync(string operationId, string userId, string operationType, string requestData, string? responseData = null, bool isSuccessful = true, string? errorMessage = null, CancellationToken cancellationToken = default);
    Task<bool> IsOperationProcessedAsync(string operationId, CancellationToken cancellationToken = default);
    Task CleanupExpiredLogsAsync(CancellationToken cancellationToken = default);
}
