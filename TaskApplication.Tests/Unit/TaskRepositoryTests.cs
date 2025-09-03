using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskApplication.Core.Entities;
using TaskApplication.Core.Models;
using TaskApplication.Infrastructure.Data;
using TaskApplication.Infrastructure.Repositories;

namespace TaskApplication.Tests.Unit;

[TestFixture]
public class TaskRepositoryTests
{
    private ApplicationDbContext _context = null!;
    private TaskRepository _repository = null!;
    private string _userId = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new TaskRepository(_context);
        _userId = Guid.NewGuid().ToString();

        // Seed a user for testing
        var user = new ApplicationUser
        {
            Id = _userId,
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            UserName = "test@example.com"
        };
        _context.Users.Add(user);
        _context.SaveChanges();
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    [Test]
    public async Task GetTasksByUserIdAsync_WithValidUserId_ShouldReturnUserTasks()
    {
        // Arrange
        var task1 = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Task 1",
            Description = "Description 1",
            UserId = _userId,
            Priority = TaskPriority.High
        };

        var task2 = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Task 2",
            Description = "Description 2",
            UserId = _userId,
            Priority = TaskPriority.Medium
        };

        var otherUserTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Other Task",
            Description = "Other Description",
            UserId = Guid.NewGuid().ToString(),
            Priority = TaskPriority.Low
        };

        await _context.Tasks.AddRangeAsync(task1, task2, otherUserTask);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetTasksByUserIdAsync(_userId);

        // Assert
        result.Should().HaveCount(2);
        result.All(t => t.UserId == _userId).Should().BeTrue();
    }

    [Test]
    public async Task GetTasksByUserIdAsync_WithPagination_ShouldReturnPagedResults()
    {
        // Arrange
        var tasks = new List<TaskEntity>();
        for (int i = 1; i <= 5; i++)
        {
            tasks.Add(new TaskEntity
            {
                Id = Guid.NewGuid().ToString(),
                Title = $"Task {i}",
                Description = $"Description {i}",
                UserId = _userId,
                Priority = TaskPriority.Medium
            });
        }

        await _context.Tasks.AddRangeAsync(tasks);
        await _context.SaveChangesAsync();

        var queryParams = new TaskQueryParams
        {
            PageNumber = 2,
            PageSize = 2
        };

        // Act
        var result = await _repository.GetTasksByUserIdAsync(_userId, queryParams);

        // Assert
        result.Should().HaveCount(2);
    }

    [Test]
    public async Task GetTasksByUserIdAsync_WithSearchFilter_ShouldReturnFilteredTasks()
    {
        // Arrange
        var task1 = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Important Meeting",
            Description = "Team meeting",
            UserId = _userId,
            Priority = TaskPriority.High
        };

        var task2 = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Grocery Shopping",
            Description = "Buy groceries",
            UserId = _userId,
            Priority = TaskPriority.Low
        };

        await _context.Tasks.AddRangeAsync(task1, task2);
        await _context.SaveChangesAsync();

        var queryParams = new TaskQueryParams
        {
            SearchTerm = "Meeting"
        };

        // Act
        var result = await _repository.GetTasksByUserIdAsync(_userId, queryParams);

        // Assert
        result.Should().HaveCount(1);
        result.First().Title.Should().Contain("Meeting");
    }

    [Test]
    public async Task GetTasksByUserIdAsync_WithCompletionFilter_ShouldReturnFilteredTasks()
    {
        // Arrange
        var completedTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Completed Task",
            Description = "This is done",
            UserId = _userId,
            IsCompleted = true,
            Priority = TaskPriority.Medium
        };

        var pendingTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Pending Task",
            Description = "This is pending",
            UserId = _userId,
            IsCompleted = false,
            Priority = TaskPriority.Medium
        };

        await _context.Tasks.AddRangeAsync(completedTask, pendingTask);
        await _context.SaveChangesAsync();

        var queryParams = new TaskQueryParams
        {
            IsCompleted = true
        };

        // Act
        var result = await _repository.GetTasksByUserIdAsync(_userId, queryParams);

        // Assert
        result.Should().HaveCount(1);
        result.First().IsCompleted.Should().BeTrue();
    }

    [Test]
    public async Task GetTasksCountByUserIdAsync_ShouldReturnCorrectCount()
    {
        // Arrange
        var tasks = new List<TaskEntity>();
        for (int i = 1; i <= 3; i++)
        {
            tasks.Add(new TaskEntity
            {
                Id = Guid.NewGuid().ToString(),
                Title = $"Task {i}",
                Description = $"Description {i}",
                UserId = _userId,
                Priority = TaskPriority.Medium
            });
        }

        await _context.Tasks.AddRangeAsync(tasks);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetTasksCountByUserIdAsync(_userId);

        // Assert
        result.Should().Be(3);
    }

    [Test]
    public async Task SearchTasksAsync_WithValidSearchTerm_ShouldReturnMatchingTasks()
    {
        // Arrange
        var task1 = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Important Meeting",
            Description = "Team sync",
            UserId = _userId,
            Priority = TaskPriority.High
        };

        var task2 = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Shopping",
            Description = "Buy meeting supplies",
            UserId = _userId,
            Priority = TaskPriority.Low
        };

        await _context.Tasks.AddRangeAsync(task1, task2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.SearchTasksAsync(_userId, "meeting");

        // Assert
        result.Should().HaveCount(2); // Both tasks contain "meeting"
    }

    [Test]
    public async Task GetTasksByStatusAsync_ShouldReturnTasksWithCorrectStatus()
    {
        // Arrange
        var completedTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Completed Task",
            Description = "Done",
            UserId = _userId,
            IsCompleted = true,
            Priority = TaskPriority.Medium
        };

        var pendingTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Pending Task",
            Description = "Not done",
            UserId = _userId,
            IsCompleted = false,
            Priority = TaskPriority.Medium
        };

        await _context.Tasks.AddRangeAsync(completedTask, pendingTask);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetTasksByStatusAsync(_userId, true);

        // Assert
        result.Should().HaveCount(1);
        result.First().IsCompleted.Should().BeTrue();
    }

    [Test]
    public async Task GetTasksByPriorityAsync_ShouldReturnTasksWithCorrectPriority()
    {
        // Arrange
        var highPriorityTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "High Priority Task",
            Description = "Urgent",
            UserId = _userId,
            Priority = TaskPriority.High
        };

        var lowPriorityTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Low Priority Task",
            Description = "Not urgent",
            UserId = _userId,
            Priority = TaskPriority.Low
        };

        await _context.Tasks.AddRangeAsync(highPriorityTask, lowPriorityTask);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetTasksByPriorityAsync(_userId, TaskPriority.High);

        // Assert
        result.Should().HaveCount(1);
        result.First().Priority.Should().Be(TaskPriority.High);
    }

    [Test]
    public async Task GetTasksDueSoonAsync_ShouldReturnTasksDueBeforeDate()
    {
        // Arrange
        var dueSoonTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Due Soon",
            Description = "Due tomorrow",
            UserId = _userId,
            DueDate = DateTime.UtcNow.AddDays(1),
            IsCompleted = false,
            Priority = TaskPriority.Medium
        };

        var dueLaterTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Due Later",
            Description = "Due next week",
            UserId = _userId,
            DueDate = DateTime.UtcNow.AddDays(7),
            IsCompleted = false,
            Priority = TaskPriority.Medium
        };

        await _context.Tasks.AddRangeAsync(dueSoonTask, dueLaterTask);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetTasksDueSoonAsync(_userId, DateTime.UtcNow.AddDays(2));

        // Assert
        result.Should().HaveCount(1);
        result.First().Title.Should().Be("Due Soon");
    }

    [Test]
    public async Task GetTaskStatisticsAsync_ShouldReturnCorrectStatistics()
    {
        // Arrange
        var completedTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Completed",
            Description = "Done",
            UserId = _userId,
            IsCompleted = true,
            Priority = TaskPriority.High
        };

        var pendingTask = new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Pending",
            Description = "Not done",
            UserId = _userId,
            IsCompleted = false,
            Priority = TaskPriority.Medium
        };

        await _context.Tasks.AddRangeAsync(completedTask, pendingTask);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetTaskStatisticsAsync(_userId);

        // Assert
        result.Should().ContainKey("TotalTasks");
        result.Should().ContainKey("CompletedTasks");
        result.Should().ContainKey("PendingTasks");
        result.Should().ContainKey("CompletionRate");
        
        result["TotalTasks"].Should().Be(2);
        result["CompletedTasks"].Should().Be(1);
        result["PendingTasks"].Should().Be(1);
        result["CompletionRate"].Should().Be(50.0);
    }
}
