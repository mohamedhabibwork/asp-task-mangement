using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskApplication.Core.Entities;
using TaskApplication.Infrastructure.Data;
using TaskApplication.Infrastructure.Repositories;

namespace TaskApplication.Tests.Unit;

[TestFixture]
public class UnitOfWorkTests
{
    private ApplicationDbContext _context = null!;
    private UnitOfWork _unitOfWork = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _unitOfWork = new UnitOfWork(_context);
    }

    [TearDown]
    public void TearDown()
    {
        _unitOfWork.Dispose();
        _context.Dispose();
    }

    [Test]
    public void Tasks_ShouldReturnTaskRepository()
    {
        // Act
        var tasksRepo = _unitOfWork.Tasks;

        // Assert
        tasksRepo.Should().NotBeNull();
        tasksRepo.Should().BeOfType<TaskRepository>();
    }

    [Test]
    public void Users_ShouldReturnGenericRepositoryForApplicationUser()
    {
        // Act
        var usersRepo = _unitOfWork.Users;

        // Assert
        usersRepo.Should().NotBeNull();
        usersRepo.Should().BeOfType<GenericRepository<ApplicationUser>>();
    }

    [Test]
    public void RefreshTokens_ShouldReturnGenericRepositoryForRefreshToken()
    {
        // Act
        var refreshTokensRepo = _unitOfWork.RefreshTokens;

        // Assert
        refreshTokensRepo.Should().NotBeNull();
        refreshTokensRepo.Should().BeOfType<GenericRepository<RefreshToken>>();
    }

    [Test]
    public void TaskAuditLogs_ShouldReturnGenericRepositoryForTaskAuditLog()
    {
        // Act
        var auditLogsRepo = _unitOfWork.TaskAuditLogs;

        // Assert
        auditLogsRepo.Should().NotBeNull();
        auditLogsRepo.Should().BeOfType<GenericRepository<TaskAuditLog>>();
    }

    [Test]
    public void OperationLogs_ShouldReturnGenericRepositoryForOperationLog()
    {
        // Act
        var operationLogsRepo = _unitOfWork.OperationLogs;

        // Assert
        operationLogsRepo.Should().NotBeNull();
        operationLogsRepo.Should().BeOfType<GenericRepository<OperationLog>>();
    }

    [Test]
    public void Repository_Generic_ShouldReturnGenericRepositoryForSpecifiedType()
    {
        // Act
        var repo = _unitOfWork.Repository<ApplicationUser>();

        // Assert
        repo.Should().NotBeNull();
        repo.Should().BeOfType<GenericRepository<ApplicationUser>>();
    }

    [Test]
    public void Tasks_Property_ShouldReturnSameInstance()
    {
        // Act
        var tasks1 = _unitOfWork.Tasks;
        var tasks2 = _unitOfWork.Tasks;

        // Assert
        tasks1.Should().BeSameAs(tasks2);
    }

    [Test]
    public void Users_Property_ShouldReturnSameInstance()
    {
        // Act
        var users1 = _unitOfWork.Users;
        var users2 = _unitOfWork.Users;

        // Assert
        users1.Should().BeSameAs(users2);
    }

    [Test]
    public async Task SaveChangesAsync_WithChanges_ShouldReturnNumberOfChanges()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            UserName = "test@example.com"
        };

        await _unitOfWork.Users.AddAsync(user);

        // Act
        var result = await _unitOfWork.SaveChangesAsync();

        // Assert
        result.Should().Be(1);
    }

    [Test]
    public async Task SaveChangesAsync_WithoutChanges_ShouldReturnZero()
    {
        // Act
        var result = await _unitOfWork.SaveChangesAsync();

        // Assert
        result.Should().Be(0);
    }

    [Test]
    public async Task BeginTransactionAsync_ShouldStartTransaction()
    {
        // Act & Assert
        await _unitOfWork.BeginTransactionAsync();
        // No exception should be thrown
    }

    [Test]
    public async Task CommitTransactionAsync_WithActiveTransaction_ShouldCommitTransaction()
    {
        // Arrange
        await _unitOfWork.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            UserName = "test@example.com"
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Act
        await _unitOfWork.CommitTransactionAsync();

        // Assert
        var savedUser = await _context.Users.FindAsync(user.Id);
        savedUser.Should().NotBeNull();
    }

    [Test]
    public async Task RollbackTransactionAsync_WithActiveTransaction_ShouldRollbackTransaction()
    {
        // Arrange
        await _unitOfWork.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            UserName = "test@example.com"
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Act
        await _unitOfWork.RollbackTransactionAsync();

        // Assert
        var savedUser = await _context.Users.FindAsync(user.Id);
        savedUser.Should().BeNull();
    }

    [Test]
    public async Task TransactionLifecycle_ShouldWorkCorrectly()
    {
        // Arrange
        var user1 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "User1",
            LastName = "Test",
            Email = "user1@example.com",
            UserName = "user1@example.com"
        };

        var user2 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "User2",
            LastName = "Test",
            Email = "user2@example.com",
            UserName = "user2@example.com"
        };

        // Act - Start transaction and add first user
        await _unitOfWork.BeginTransactionAsync();
        await _unitOfWork.Users.AddAsync(user1);
        await _unitOfWork.SaveChangesAsync();
        await _unitOfWork.CommitTransactionAsync();

        // Start another transaction and add second user, then rollback
        await _unitOfWork.BeginTransactionAsync();
        await _unitOfWork.Users.AddAsync(user2);
        await _unitOfWork.SaveChangesAsync();
        await _unitOfWork.RollbackTransactionAsync();

        // Assert
        var savedUser1 = await _context.Users.FindAsync(user1.Id);
        var savedUser2 = await _context.Users.FindAsync(user2.Id);

        savedUser1.Should().NotBeNull(); // Should be committed
        savedUser2.Should().BeNull(); // Should be rolled back
    }

    [Test]
    public void Dispose_ShouldDisposeContext()
    {
        // Act
        _unitOfWork.Dispose();

        // Assert
        // No exception should be thrown
        // Context should be disposed (we can't directly test this without exposing internal state)
    }

    [Test]
    public void Repository_Generic_ShouldCreateNewInstanceEachTime()
    {
        // Act
        var repo1 = _unitOfWork.Repository<ApplicationUser>();
        var repo2 = _unitOfWork.Repository<ApplicationUser>();

        // Assert
        repo1.Should().NotBeSameAs(repo2);
    }
}
