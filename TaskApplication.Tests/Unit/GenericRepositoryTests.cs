using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskApplication.Core.Entities;
using TaskApplication.Infrastructure.Data;
using TaskApplication.Infrastructure.Repositories;

namespace TaskApplication.Tests.Unit;

[TestFixture]
public class GenericRepositoryTests
{
    private ApplicationDbContext _context = null!;
    private GenericRepository<ApplicationUser> _repository = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new GenericRepository<ApplicationUser>(_context);
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    [Test]
    public async Task AddAsync_WithValidEntity_ShouldAddEntity()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        // Act
        var result = await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(user.Id);
        
        var savedUser = await _context.Users.FindAsync(user.Id);
        savedUser.Should().NotBeNull();
        savedUser!.FirstName.Should().Be("John");
    }

    [Test]
    public async Task GetByIdAsync_WithExistingId_ShouldReturnEntity()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Jane",
            LastName = "Smith",
            Email = "jane.smith@example.com",
            UserName = "jane.smith@example.com"
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.FirstName.Should().Be("Jane");
    }

    [Test]
    public async Task GetByIdAsync_WithNonExistingId_ShouldReturnNull()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid().ToString();

        // Act
        var result = await _repository.GetByIdAsync(nonExistingId);

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task FindAsync_WithValidPredicate_ShouldReturnMatchingEntities()
    {
        // Arrange
        var user1 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        var user2 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane.doe@example.com",
            UserName = "jane.doe@example.com"
        };

        await _context.Users.AddRangeAsync(user1, user2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.FindAsync(u => u.LastName == "Doe");

        // Assert
        result.Should().HaveCount(2);
        result.All(u => u.LastName == "Doe").Should().BeTrue();
    }

    [Test]
    public async Task FirstOrDefaultAsync_WithValidPredicate_ShouldReturnFirstMatch()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.FirstOrDefaultAsync(u => u.Email == "john.doe@example.com");

        // Assert
        result.Should().NotBeNull();
        result!.FirstName.Should().Be("John");
    }

    [Test]
    public async Task FirstOrDefaultAsync_WithNoMatch_ShouldReturnNull()
    {
        // Act
        var result = await _repository.FirstOrDefaultAsync(u => u.Email == "nonexistent@example.com");

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task UpdateAsync_WithValidEntity_ShouldUpdateEntity()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        user.FirstName = "Johnny";
        var result = await _repository.UpdateAsync(user);
        await _context.SaveChangesAsync();

        // Assert
        result.FirstName.Should().Be("Johnny");
        
        var updatedUser = await _context.Users.FindAsync(user.Id);
        updatedUser!.FirstName.Should().Be("Johnny");
    }

    [Test]
    public async Task DeleteAsync_WithValidEntity_ShouldRemoveEntity()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteAsync(user);
        await _context.SaveChangesAsync();

        // Assert
        var deletedUser = await _context.Users.FindAsync(user.Id);
        deletedUser.Should().BeNull();
    }

    [Test]
    public async Task ExistsAsync_WithExistingId_ShouldReturnTrue()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(user.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task ExistsAsync_WithNonExistingId_ShouldReturnFalse()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid().ToString();

        // Act
        var result = await _repository.ExistsAsync(nonExistingId);

        // Assert
        result.Should().BeFalse();
    }

    [Test]
    public async Task CountAsync_WithoutPredicate_ShouldReturnTotalCount()
    {
        // Arrange
        var user1 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        var user2 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Jane",
            LastName = "Smith",
            Email = "jane.smith@example.com",
            UserName = "jane.smith@example.com"
        };

        await _context.Users.AddRangeAsync(user1, user2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.CountAsync();

        // Assert
        result.Should().Be(2);
    }

    [Test]
    public async Task CountAsync_WithPredicate_ShouldReturnFilteredCount()
    {
        // Arrange
        var user1 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            UserName = "john.doe@example.com"
        };

        var user2 = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane.doe@example.com",
            UserName = "jane.doe@example.com"
        };

        await _context.Users.AddRangeAsync(user1, user2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.CountAsync(u => u.LastName == "Doe");

        // Assert
        result.Should().Be(2);
    }
}
