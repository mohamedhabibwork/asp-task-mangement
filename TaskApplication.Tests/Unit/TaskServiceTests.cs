using FluentAssertions;
using Moq;
using TaskApplication.Core.Entities;
using TaskApplication.Core.Interfaces;
using TaskApplication.Infrastructure.Services;
using TaskApplication.Tests.Utilities;

namespace TaskApplication.Tests.Unit;

[TestFixture]
public class TaskServiceTests
{
    private Mock<IUnitOfWork> _mockUnitOfWork = null!;
    private Mock<ITaskRepository> _mockTaskRepository = null!;
    private Mock<IAuditService> _mockAuditService = null!;
    private TaskService _taskService = null!;

    [SetUp]
    public void SetUp()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockTaskRepository = new Mock<ITaskRepository>();
        _mockAuditService = new Mock<IAuditService>();
        
        _mockUnitOfWork.Setup(x => x.Tasks).Returns(_mockTaskRepository.Object);
        
        _taskService = new TaskService(_mockUnitOfWork.Object, _mockAuditService.Object);
    }

    [Test]
    public async Task CreateTaskAsync_WithValidData_ShouldCreateTask()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var title = "Test Task";
        var description = "Test Description";
        var priority = TaskPriority.High;
        var dueDate = DateTime.UtcNow.AddDays(7);

        var expectedTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            UserId = userId,
            Title = title,
            Description = description,
            Priority = priority,
            DueDate = dueDate
        };

        _mockTaskRepository
            .Setup(x => x.AddAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTask);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _taskService.CreateTaskAsync(userId, title, description, priority, dueDate);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(userId);
        result.Title.Should().Be(title);
        result.Description.Should().Be(description);
        result.Priority.Should().Be(priority);
        result.DueDate.Should().Be(dueDate);
        result.IsCompleted.Should().BeFalse();

        _mockTaskRepository.Verify(x => x.AddAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockAuditService.Verify(x => x.LogTaskActionAsync(
            It.IsAny<string>(),
            userId,
            "CREATE",
            null,
            It.IsAny<string>(),
            "Task created",
            "",
            "",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UpdateTaskAsync_WithValidData_ShouldUpdateTask()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var title = "Updated Task";
        var description = "Updated Description";
        var priority = TaskPriority.Low;
        var dueDate = DateTime.UtcNow.AddDays(14);

        var existingTask = TestDataBuilder.CreateValidTask(userId);
        existingTask.Id = taskId;

        _mockTaskRepository
            .Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        _mockTaskRepository
            .Setup(x => x.UpdateAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _taskService.UpdateTaskAsync(taskId, userId, title, description, priority, dueDate);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(taskId);
        result.Title.Should().Be(title);
        result.Description.Should().Be(description);
        result.Priority.Should().Be(priority);
        result.DueDate.Should().Be(dueDate);

        _mockTaskRepository.Verify(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>()), Times.Once);
        _mockTaskRepository.Verify(x => x.UpdateAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockAuditService.Verify(x => x.LogTaskActionAsync(
            taskId,
            userId,
            "UPDATE",
            It.IsAny<string>(),
            It.IsAny<string>(),
            "Task updated",
            "",
            "",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UpdateTaskAsync_WithNonExistentTask_ShouldThrowArgumentException()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();

        _mockTaskRepository
            .Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskEntity?)null);

        // Act & Assert
        var act = async () => await _taskService.UpdateTaskAsync(taskId, userId, "Title", "Description", TaskPriority.Medium, null);
        
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("Task not found*");
    }

    [Test]
    public async Task UpdateTaskAsync_WithUnauthorizedUser_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var differentUserId = Guid.NewGuid().ToString();

        var existingTask = TestDataBuilder.CreateValidTask(userId);
        existingTask.Id = taskId;

        _mockTaskRepository
            .Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        // Act & Assert
        var act = async () => await _taskService.UpdateTaskAsync(taskId, differentUserId, "Title", "Description", TaskPriority.Medium, null);
        
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("User does not have permission to update this task");
    }

    [Test]
    public async Task ToggleTaskStatusAsync_WithIncompleteTask_ShouldMarkAsCompleted()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();

        var existingTask = TestDataBuilder.CreateValidTask(userId);
        existingTask.Id = taskId;
        existingTask.IsCompleted = false;

        _mockTaskRepository
            .Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        _mockTaskRepository
            .Setup(x => x.UpdateAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _taskService.ToggleTaskStatusAsync(taskId, userId);

        // Assert
        result.Should().NotBeNull();
        result.IsCompleted.Should().BeTrue();
        result.CompletedAt.Should().NotBeNull();

        _mockAuditService.Verify(x => x.LogTaskActionAsync(
            taskId,
            userId,
            "STATUS_TOGGLE",
            "Status: Incomplete",
            "Status: Completed",
            "Task status changed from Incomplete to Completed",
            "",
            "",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DeleteTaskAsync_WithValidTask_ShouldSoftDeleteTask()
    {
        // Arrange
        var taskId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();

        var existingTask = TestDataBuilder.CreateValidTask(userId);
        existingTask.Id = taskId;

        _mockTaskRepository
            .Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        _mockUnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _taskService.DeleteTaskAsync(taskId, userId);

        // Assert
        _mockTaskRepository.Verify(x => x.SoftDeleteAsync(existingTask, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockAuditService.Verify(x => x.LogTaskActionAsync(
            taskId,
            userId,
            "DELETE",
            It.IsAny<string>(),
            null,
            "Task deleted",
            "",
            "",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetTasksByUserIdAsync_ShouldReturnUserTasks()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var expectedTasks = new List<TaskEntity>
        {
            TestDataBuilder.CreateValidTask(userId),
            TestDataBuilder.CreateValidTask(userId)
        };

        _mockTaskRepository
            .Setup(x => x.GetTasksByUserIdAsync(userId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTasks);

        // Act
        var result = await _taskService.GetTasksByUserIdAsync(userId);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.All(t => t.UserId == userId).Should().BeTrue();
    }

    [Test]
    public async Task GetTasksCountAsync_ShouldReturnCorrectCount()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var expectedCount = 5;

        _mockTaskRepository
            .Setup(x => x.GetTasksCountByUserIdAsync(userId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedCount);

        // Act
        var result = await _taskService.GetTasksCountAsync(userId);

        // Assert
        result.Should().Be(expectedCount);
    }
}
