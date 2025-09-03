using FluentAssertions;
using Moq;
using TaskApplication.Core.Entities;
using TaskApplication.Core.Interfaces;
using TaskApplication.Infrastructure.Services;

namespace TaskApplication.Tests.Unit;

[TestFixture]
public class AuditServiceTests
{
    private Mock<IUnitOfWork> _mockUnitOfWork = null!;
    private Mock<IRepository<TaskAuditLog>> _mockTaskAuditLogRepository = null!;
    private Mock<IRepository<OperationLog>> _mockOperationLogRepository = null!;
    private AuditService _auditService = null!;

    [SetUp]
    public void SetUp()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockTaskAuditLogRepository = new Mock<IRepository<TaskAuditLog>>();
        _mockOperationLogRepository = new Mock<IRepository<OperationLog>>();
        
        _mockUnitOfWork.Setup(x => x.TaskAuditLogs).Returns(_mockTaskAuditLogRepository.Object);
        _mockUnitOfWork.Setup(x => x.OperationLogs).Returns(_mockOperationLogRepository.Object);
        
        _auditService = new AuditService(_mockUnitOfWork.Object);
    }

    [Test]
    public async Task LogTaskActionAsync_WithValidData_ShouldCreateAuditLog()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var action = "CREATE";
        var oldValues = "null";
        var newValues = "Title: Test Task";
        var description = "Task created";
        var additionalData = "Additional info";
        var correlationId = Guid.NewGuid().ToString();

        _mockTaskAuditLogRepository
            .Setup(x => x.AddAsync(It.IsAny<TaskAuditLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskAuditLog log, CancellationToken ct) => log);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _auditService.LogTaskActionAsync(taskId, userId, action, oldValues, newValues, description, additionalData, correlationId);

        // Assert
        _mockTaskAuditLogRepository.Verify(x => x.AddAsync(
            It.Is<TaskAuditLog>(log => 
                log.TaskId == taskId &&
                log.UserId == userId &&
                log.Action == action &&
                log.OldValues == oldValues &&
                log.NewValues == newValues &&
                log.Description == description &&
                log.AdditionalData == additionalData &&
                log.CorrelationId == correlationId
            ), 
            It.IsAny<CancellationToken>()), Times.Once);

        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task LogTaskActionAsync_WithoutCorrelationId_ShouldGenerateCorrelationId()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var action = "UPDATE";
        var description = "Task updated";

        _mockTaskAuditLogRepository
            .Setup(x => x.AddAsync(It.IsAny<TaskAuditLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskAuditLog log, CancellationToken ct) => log);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _auditService.LogTaskActionAsync(taskId, userId, action, null, null, description);

        // Assert
        _mockTaskAuditLogRepository.Verify(x => x.AddAsync(
            It.Is<TaskAuditLog>(log => 
                log.CorrelationId != null &&
                log.CorrelationId != string.Empty
            ), 
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task LogOperationAsync_WithValidData_ShouldCreateOperationLog()
    {
        // Arrange
        var operationId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var operationType = "CREATE_TASK";
        var requestData = "{ \"title\": \"Test Task\" }";
        var responseData = "{ \"id\": \"123\" }";
        var isSuccessful = true;
        var errorMessage = "No error";

        _mockOperationLogRepository
            .Setup(x => x.AddAsync(It.IsAny<OperationLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OperationLog log, CancellationToken ct) => log);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _auditService.LogOperationAsync(operationId, userId, operationType, requestData, responseData, isSuccessful, errorMessage);

        // Assert
        _mockOperationLogRepository.Verify(x => x.AddAsync(
            It.Is<OperationLog>(log => 
                log.OperationId == operationId &&
                log.UserId == userId &&
                log.OperationType == operationType &&
                log.RequestData == requestData &&
                log.ResponseData == responseData &&
                log.IsSuccessful == isSuccessful &&
                log.ErrorMessage == errorMessage
            ), 
            It.IsAny<CancellationToken>()), Times.Once);

        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task LogOperationAsync_WithDefaultValues_ShouldCreateOperationLogWithDefaults()
    {
        // Arrange
        var operationId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var operationType = "DELETE_TASK";
        var requestData = "{ \"id\": \"123\" }";

        _mockOperationLogRepository
            .Setup(x => x.AddAsync(It.IsAny<OperationLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OperationLog log, CancellationToken ct) => log);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _auditService.LogOperationAsync(operationId, userId, operationType, requestData);

        // Assert
        _mockOperationLogRepository.Verify(x => x.AddAsync(
            It.Is<OperationLog>(log => 
                log.ResponseData == null &&
                log.IsSuccessful == true &&
                log.ErrorMessage == null
            ), 
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task IsOperationProcessedAsync_WithExistingOperation_ShouldReturnTrue()
    {
        // Arrange
        var operationId = Guid.NewGuid().ToString();
        var existingOperation = new OperationLog
        {
            OperationId = operationId,
            UserId = Guid.NewGuid().ToString(),
            OperationType = "CREATE_TASK",
            RequestData = "test"
        };

        _mockOperationLogRepository
            .Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<OperationLog, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OperationLog> { existingOperation });

        // Act
        var result = await _auditService.IsOperationProcessedAsync(operationId);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task IsOperationProcessedAsync_WithNonExistingOperation_ShouldReturnFalse()
    {
        // Arrange
        var operationId = Guid.NewGuid().ToString();

        _mockOperationLogRepository
            .Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<OperationLog, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OperationLog>());

        // Act
        var result = await _auditService.IsOperationProcessedAsync(operationId);

        // Assert
        result.Should().BeFalse();
    }

    [Test]
    public async Task CleanupExpiredLogsAsync_WithExpiredLogs_ShouldDeleteExpiredLogs()
    {
        // Arrange
        var expiredLog1 = new OperationLog
        {
            Id = Guid.NewGuid().ToString(),
            OperationId = Guid.NewGuid().ToString(),
            UserId = Guid.NewGuid().ToString(),
            OperationType = "CREATE_TASK",
            RequestData = "test",
            ExpiresAt = DateTime.UtcNow.AddHours(-1) // Expired
        };

        var expiredLog2 = new OperationLog
        {
            Id = Guid.NewGuid().ToString(),
            OperationId = Guid.NewGuid().ToString(),
            UserId = Guid.NewGuid().ToString(),
            OperationType = "UPDATE_TASK",
            RequestData = "test",
            ExpiresAt = DateTime.UtcNow.AddHours(-2) // Expired
        };

        var expiredLogs = new List<OperationLog> { expiredLog1, expiredLog2 };

        _mockOperationLogRepository
            .Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<OperationLog, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expiredLogs);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        await _auditService.CleanupExpiredLogsAsync();

        // Assert
        _mockOperationLogRepository.Verify(x => x.DeleteAsync(expiredLog1, It.IsAny<CancellationToken>()), Times.Once);
        _mockOperationLogRepository.Verify(x => x.DeleteAsync(expiredLog2, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CleanupExpiredLogsAsync_WithNoExpiredLogs_ShouldNotDeleteAnyLogs()
    {
        // Arrange
        _mockOperationLogRepository
            .Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<OperationLog, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OperationLog>());

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        await _auditService.CleanupExpiredLogsAsync();

        // Assert
        _mockOperationLogRepository.Verify(x => x.DeleteAsync(It.IsAny<OperationLog>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
