using TaskApplication.Core.Entities;
using TaskApplication.Core.Interfaces;

namespace TaskApplication.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly IUnitOfWork _unitOfWork;

    public AuditService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task LogTaskActionAsync(string taskId, string userId, string action, string? oldValues, string? newValues, string description, string? additionalData = null, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        var auditLog = new TaskAuditLog
        {
            TaskId = taskId,
            UserId = userId,
            Action = action,
            OldValues = oldValues,
            NewValues = newValues,
            Description = description,
            AdditionalData = additionalData,
            CorrelationId = correlationId ?? Guid.NewGuid().ToString()
        };

        await _unitOfWork.TaskAuditLogs.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task LogOperationAsync(string operationId, string userId, string operationType, string requestData, string? responseData = null, bool isSuccessful = true, string? errorMessage = null, CancellationToken cancellationToken = default)
    {
        var operationLog = new OperationLog
        {
            OperationId = operationId,
            UserId = userId,
            OperationType = operationType,
            RequestData = requestData,
            ResponseData = responseData,
            IsSuccessful = isSuccessful,
            ErrorMessage = errorMessage
        };

        await _unitOfWork.OperationLogs.AddAsync(operationLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsOperationProcessedAsync(string operationId, CancellationToken cancellationToken = default)
    {
        var existingOperation = await _unitOfWork.OperationLogs.FindAsync(
            op => op.OperationId == operationId,
            cancellationToken);

        return existingOperation.Any();
    }

    public async Task CleanupExpiredLogsAsync(CancellationToken cancellationToken = default)
    {
        var expiredLogs = await _unitOfWork.OperationLogs.FindAsync(
            op => op.ExpiresAt <= DateTime.UtcNow,
            cancellationToken);

        foreach (var log in expiredLogs)
        {
            await _unitOfWork.OperationLogs.DeleteAsync(log, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
