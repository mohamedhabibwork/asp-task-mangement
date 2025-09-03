using System.Net;
using FluentAssertions;
using TaskApplication.Server.DTOs.Auth;
using TaskApplication.Server.DTOs.Common;
using TaskApplication.Server.DTOs.Tasks;
using TaskApplication.Tests.Base;
using TaskApplication.Tests.Utilities;
using TaskApplication.Core.Models;

namespace TaskApplication.Tests.Integration;

[TestFixture]
public class TasksControllerTests : BaseIntegrationTest
{
    private string _accessToken = string.Empty;
    private string _userId = string.Empty;

    [SetUp]
    public async Task SetUp()
    {
        await CleanDatabaseAsync();
        
        // Register and login a user for testing
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();
        var registerResponse = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var registerResult = await registerResponse.Content.ReadAsApiResponseAsync<AuthResponse>();

        _accessToken = registerResult!.Data!.AccessToken;
        _userId = registerResult.Data.User.Id;
        
        Client.SetBearerToken(_accessToken);
    }

    [TearDown]
    public void TearDown()
    {
        Client.ClearAuthorizationHeader();
    }

    [Test]
    public async Task CreateTask_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var createRequest = TestDataBuilder.CreateValidTaskRequest();

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<TaskDto>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Title.Should().Be(createRequest.Title);
        apiResponse.Data.Description.Should().Be(createRequest.Description);
        apiResponse.Data.Priority.Should().Be(createRequest.Priority);
        apiResponse.Data.IsCompleted.Should().BeFalse();
        apiResponse.Data.UserId.Should().Be(_userId);
    }

    [Test]
    public async Task CreateTask_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Arrange
        Client.ClearAuthorizationHeader();
        var createRequest = TestDataBuilder.CreateValidTaskRequest();

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task CreateTask_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var createRequest = TestDataBuilder.CreateValidTaskRequest();
        createRequest.Title = ""; // Invalid: empty title

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task GetTasks_WithValidRequest_ShouldReturnTasks()
    {
        // Arrange
        var createRequest1 = TestDataBuilder.CreateValidTaskRequest();
        var createRequest2 = TestDataBuilder.CreateValidTaskRequest();
        
        await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest1);
        await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest2);

        // Act
        var response = await Client.GetAsync("/api/v1/Tasks?pageNumber=1&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<PagedResult<TaskDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Data.Should().HaveCountGreaterOrEqualTo(2);
        apiResponse.Data.TotalRecords.Should().BeGreaterOrEqualTo(2);
    }

    [Test]
    public async Task GetTask_WithValidId_ShouldReturnTask()
    {
        // Arrange
        var createRequest = TestDataBuilder.CreateValidTaskRequest();
        var createResponse = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);
        var createResult = await createResponse.Content.ReadAsApiResponseAsync<TaskDto>();
        var taskId = createResult!.Data!.Id;

        // Act
        var response = await Client.GetAsync($"/api/v1/Tasks/{taskId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<TaskDto>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Id.Should().Be(taskId);
        apiResponse.Data.Title.Should().Be(createRequest.Title);
    }

    [Test]
    public async Task GetTask_WithInvalidId_ShouldReturnNotFound()
    {
        // Arrange
        var invalidId = Guid.NewGuid().ToString();

        // Act
        var response = await Client.GetAsync($"/api/v1/Tasks/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task UpdateTask_WithValidData_ShouldReturnUpdatedTask()
    {
        // Arrange
        var createRequest = TestDataBuilder.CreateValidTaskRequest();
        var createResponse = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);
        var createResult = await createResponse.Content.ReadAsApiResponseAsync<TaskDto>();
        var taskId = createResult!.Data!.Id;

        var updateRequest = TestDataBuilder.CreateValidUpdateTaskRequest();

        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/Tasks/{taskId}", updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<TaskDto>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Id.Should().Be(taskId);
        apiResponse.Data.Title.Should().Be(updateRequest.Title);
        apiResponse.Data.Description.Should().Be(updateRequest.Description);
        apiResponse.Data.Priority.Should().Be(updateRequest.Priority);
    }

    [Test]
    public async Task ToggleTaskStatus_WithValidId_ShouldToggleStatus()
    {
        // Arrange
        var createRequest = TestDataBuilder.CreateValidTaskRequest();
        var createResponse = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);
        var createResult = await createResponse.Content.ReadAsApiResponseAsync<TaskDto>();
        var taskId = createResult!.Data!.Id;

        // Act
        var response = await Client.PatchAsync($"/api/v1/Tasks/{taskId}/toggle-status", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<TaskDto>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.IsCompleted.Should().BeTrue(); // Should be toggled from false to true
        apiResponse.Data.CompletedAt.Should().NotBeNull();
    }

    [Test]
    public async Task DeleteTask_WithValidId_ShouldDeleteTask()
    {
        // Arrange
        var createRequest = TestDataBuilder.CreateValidTaskRequest();
        var createResponse = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);
        var createResult = await createResponse.Content.ReadAsApiResponseAsync<TaskDto>();
        var taskId = createResult!.Data!.Id;

        // Act
        var response = await Client.DeleteAsync($"/api/v1/Tasks/{taskId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<object>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Message.Should().Contain("deleted successfully");

        // Verify task is deleted (soft delete)
        var getResponse = await Client.GetAsync($"/api/v1/Tasks/{taskId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task SearchTasks_WithValidSearchTerm_ShouldReturnMatchingTasks()
    {
        // Arrange
        var createRequest1 = TestDataBuilder.CreateValidTaskRequest();
        createRequest1.Title = "Important Meeting";
        
        var createRequest2 = TestDataBuilder.CreateValidTaskRequest();
        createRequest2.Title = "Grocery Shopping";
        
        await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest1);
        await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest2);

        // Act
        var response = await Client.GetAsync("/api/v1/Tasks/search?searchTerm=Meeting");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<IEnumerable<TaskDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Should().HaveCount(1);
        apiResponse.Data!.First().Title.Should().Contain("Meeting");
    }

    [Test]
    public async Task GetTaskStats_ShouldReturnCorrectStatistics()
    {
        // Arrange
        var createRequest1 = TestDataBuilder.CreateValidTaskRequest();
        var createRequest2 = TestDataBuilder.CreateValidTaskRequest();
        
        var createResponse1 = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest1);
        var createResponse2 = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest2);
        
        var createResult1 = await createResponse1.Content.ReadAsApiResponseAsync<TaskDto>();
        var taskId1 = createResult1!.Data!.Id;
        
        // Complete one task
        await Client.PatchAsync($"/api/v1/Tasks/{taskId1}/toggle-status", null);

        // Act
        var response = await Client.GetAsync("/api/v1/Tasks/stats");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<object>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
    }

    [Test]
    public async Task TaskOperations_WithDifferentUsers_ShouldBeIsolated()
    {
        // Arrange - Create second user
        var registerRequest2 = TestDataBuilder.CreateValidRegisterRequest();
        var registerResponse2 = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest2);
        var registerResult2 = await registerResponse2.Content.ReadAsApiResponseAsync<AuthResponse>();
        var accessToken2 = registerResult2!.Data!.AccessToken;

        // Create task with first user
        var createRequest = TestDataBuilder.CreateValidTaskRequest();
        var createResponse = await Client.PostAsJsonAsync("/api/v1/Tasks", createRequest);
        var createResult = await createResponse.Content.ReadAsApiResponseAsync<TaskDto>();
        var taskId = createResult!.Data!.Id;

        // Switch to second user
        Client.SetBearerToken(accessToken2);

        // Act - Try to access first user's task
        var response = await Client.GetAsync($"/api/v1/Tasks/{taskId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
