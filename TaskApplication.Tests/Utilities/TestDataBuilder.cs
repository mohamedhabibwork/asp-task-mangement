using AutoFixture;
using TaskApplication.Core.Entities;
using TaskApplication.Server.DTOs.Auth;
using TaskApplication.Server.DTOs.Tasks;

namespace TaskApplication.Tests.Utilities;

public static class TestDataBuilder
{
    private static readonly Fixture _fixture = new();

    public static RegisterRequest CreateValidRegisterRequest()
    {
        return new RegisterRequest
        {
            FirstName = "John",
            LastName = "Doe",
            Email = $"test{Guid.NewGuid():N}@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };
    }

    public static LoginRequest CreateValidLoginRequest(string email = "test@example.com", string password = "Password123!")
    {
        return new LoginRequest
        {
            Email = email,
            Password = password,
            RememberMe = false
        };
    }

    public static CreateTaskRequest CreateValidTaskRequest()
    {
        var title = _fixture.Create<string>();
        var description = _fixture.Create<string>();
        
        return new CreateTaskRequest
        {
            Title = title.Length > 50 ? title[..50] : title, // Limit title length
            Description = description.Length > 200 ? description[..200] : description, // Limit description length
            Priority = TaskPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(7)
        };
    }

    public static UpdateTaskRequest CreateValidUpdateTaskRequest()
    {
        var title = _fixture.Create<string>();
        var description = _fixture.Create<string>();
        
        return new UpdateTaskRequest
        {
            Title = title.Length > 50 ? title[..50] : title,
            Description = description.Length > 200 ? description[..200] : description,
            Priority = TaskPriority.High,
            DueDate = DateTime.UtcNow.AddDays(14)
        };
    }

    public static ApplicationUser CreateValidUser()
    {
        return new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Test",
            LastName = "User",
            Email = $"test{Guid.NewGuid():N}@example.com",
            UserName = $"test{Guid.NewGuid():N}@example.com",
            EmailConfirmed = true
        };
    }

    public static TaskEntity CreateValidTask(string userId)
    {
        var title = _fixture.Create<string>();
        var description = _fixture.Create<string>();
        
        return new TaskEntity
        {
            Id = Guid.NewGuid().ToString(),
            Title = title.Length > 50 ? title[..50] : title,
            Description = description.Length > 200 ? description[..200] : description,
            UserId = userId,
            Priority = TaskPriority.Medium,
            IsCompleted = false,
            CreatedAt = DateTime.UtcNow
        };
    }
}
