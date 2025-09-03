using System.Net;
using FluentAssertions;
using TaskApplication.Server.DTOs.Auth;
using TaskApplication.Server.DTOs.Common;
using TaskApplication.Tests.Base;
using TaskApplication.Tests.Utilities;

namespace TaskApplication.Tests.Integration;

[TestFixture]
public class AuthControllerTests : BaseIntegrationTest
{
    [SetUp]
    public async Task SetUp()
    {
        await CleanDatabaseAsync();
    }

    [Test]
    public async Task Register_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<AuthResponse>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.User.Should().NotBeNull();
        apiResponse.Data.User.Email.Should().Be(registerRequest.Email);
        apiResponse.Data.User.FirstName.Should().Be(registerRequest.FirstName);
        apiResponse.Data.User.LastName.Should().Be(registerRequest.LastName);
    }

    [Test]
    public async Task Register_WithInvalidEmail_ShouldReturnBadRequest()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();
        registerRequest.Email = "invalid-email";

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Register_WithMismatchedPasswords_ShouldReturnBadRequest()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();
        registerRequest.ConfirmPassword = "DifferentPassword123!";

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Register_WithDuplicateEmail_ShouldReturnBadRequest()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();

        // Act - Register first time
        await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        
        // Act - Register second time with same email
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<AuthResponse>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeFalse();
        apiResponse.Message.Should().Contain("already exists");
    }

    [Test]
    public async Task Login_WithValidCredentials_ShouldReturnSuccess()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();
        await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        var loginRequest = TestDataBuilder.CreateValidLoginRequest(registerRequest.Email, registerRequest.Password);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<AuthResponse>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
    }

    [Test]
    public async Task Login_WithInvalidCredentials_ShouldReturnBadRequest()
    {
        // Arrange
        var loginRequest = TestDataBuilder.CreateValidLoginRequest("nonexistent@example.com", "WrongPassword123!");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<AuthResponse>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeFalse();
        apiResponse.Message.Should().Contain("Invalid email or password");
    }

    [Test]
    public async Task RefreshToken_WithValidToken_ShouldReturnNewTokens()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();
        var registerResponse = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var registerResult = await registerResponse.Content.ReadAsApiResponseAsync<AuthResponse>();

        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = registerResult!.Data!.RefreshToken
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/refresh-token", refreshTokenRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<AuthResponse>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBe(registerResult.Data.RefreshToken); // Should be a new token
    }

    [Test]
    public async Task RefreshToken_WithInvalidToken_ShouldReturnBadRequest()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/refresh-token", refreshTokenRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<AuthResponse>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeFalse();
        apiResponse.Message.Should().Contain("Invalid refresh token");
    }

    [Test]
    public async Task RevokeToken_WithValidToken_ShouldReturnSuccess()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();
        var registerResponse = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var registerResult = await registerResponse.Content.ReadAsApiResponseAsync<AuthResponse>();

        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = registerResult!.Data!.RefreshToken
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/revoke-token", refreshTokenRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadAsApiResponseAsync<object>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Message.Should().Contain("revoked successfully");
    }

    [Test]
    public async Task ApiVersioning_ShouldWorkForBothV1AndV2()
    {
        // Arrange
        var registerRequest = TestDataBuilder.CreateValidRegisterRequest();

        // Act - Test v1
        var responseV1 = await Client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        
        // Clean up for v2 test
        await CleanDatabaseAsync();
        
        // Act - Test v2
        var responseV2 = await Client.PostAsJsonAsync("/api/v2/auth/register", registerRequest);

        // Assert
        responseV1.StatusCode.Should().Be(HttpStatusCode.OK);
        responseV2.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
