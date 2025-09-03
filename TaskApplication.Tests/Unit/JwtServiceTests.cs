using System.Security.Claims;
using FluentAssertions;
using Microsoft.Extensions.Options;
using TaskApplication.Core.Entities;
using TaskApplication.Core.Models;
using TaskApplication.Infrastructure.Services;
using TaskApplication.Tests.Utilities;

namespace TaskApplication.Tests.Unit;

[TestFixture]
public class JwtServiceTests
{
    private JwtService _jwtService = null!;
    private JwtSettings _jwtSettings = null!;

    [SetUp]
    public void SetUp()
    {
        _jwtSettings = new JwtSettings
        {
            SecretKey = "test-super-secret-key-here-must-be-at-least-256-bits-long-for-security",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        };

        var options = Options.Create(_jwtSettings);
        _jwtService = new JwtService(options);
    }

    [Test]
    public void GenerateAccessToken_WithValidUser_ShouldReturnValidToken()
    {
        // Arrange
        var user = TestDataBuilder.CreateValidUser();
        var roles = new List<string> { "User", "Admin" };

        // Act
        var token = _jwtService.GenerateAccessToken(user, roles);

        // Assert
        token.Should().NotBeNullOrEmpty();
        token.Split('.').Should().HaveCount(3); // JWT should have 3 parts
    }

    [Test]
    public void GenerateRefreshToken_WithValidUserId_ShouldReturnValidRefreshToken()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();

        // Act
        var refreshToken = _jwtService.GenerateRefreshToken(userId);

        // Assert
        refreshToken.Should().NotBeNull();
        refreshToken.Token.Should().NotBeNullOrEmpty();
        refreshToken.UserId.Should().Be(userId);
        refreshToken.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
        refreshToken.IsActive.Should().BeTrue();
        refreshToken.IsExpired.Should().BeFalse();
        refreshToken.IsRevoked.Should().BeFalse();
    }

    [Test]
    public void GetPrincipalFromExpiredToken_WithValidExpiredToken_ShouldReturnPrincipal()
    {
        // Arrange
        var user = TestDataBuilder.CreateValidUser();
        var roles = new List<string> { "User" };
        var token = _jwtService.GenerateAccessToken(user, roles);

        // Act
        var principal = _jwtService.GetPrincipalFromExpiredToken(token);

        // Assert
        principal.Should().NotBeNull();
        principal!.Identity.Should().NotBeNull();
        principal.Identity!.IsAuthenticated.Should().BeTrue();
        
        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
        userIdClaim.Should().NotBeNull();
        userIdClaim!.Value.Should().Be(user.Id);
        
        var emailClaim = principal.FindFirst(ClaimTypes.Email);
        emailClaim.Should().NotBeNull();
        emailClaim!.Value.Should().Be(user.Email);
    }

    [Test]
    public void GetPrincipalFromExpiredToken_WithInvalidToken_ShouldReturnNull()
    {
        // Arrange
        var invalidToken = "invalid.token.here";

        // Act
        var principal = _jwtService.GetPrincipalFromExpiredToken(invalidToken);

        // Assert
        principal.Should().BeNull();
    }

    [Test]
    public void GetUserIdFromToken_WithValidToken_ShouldReturnUserId()
    {
        // Arrange
        var user = TestDataBuilder.CreateValidUser();
        var roles = new List<string> { "User" };
        var token = _jwtService.GenerateAccessToken(user, roles);

        // Act
        var userId = _jwtService.GetUserIdFromToken(token);

        // Assert
        userId.Should().Be(user.Id);
    }

    [Test]
    public void GetUserIdFromToken_WithInvalidToken_ShouldReturnNull()
    {
        // Arrange
        var invalidToken = "invalid.token.here";

        // Act
        var userId = _jwtService.GetUserIdFromToken(invalidToken);

        // Assert
        userId.Should().BeNull();
    }

    [Test]
    public async Task IsTokenBlacklistedAsync_WithBlacklistedToken_ShouldReturnTrue()
    {
        // Arrange
        var token = "test-token";
        var expiration = DateTime.UtcNow.AddHours(1);
        
        await _jwtService.BlacklistTokenAsync(token, expiration);

        // Act
        var isBlacklisted = await _jwtService.IsTokenBlacklistedAsync(token);

        // Assert
        isBlacklisted.Should().BeTrue();
    }

    [Test]
    public async Task IsTokenBlacklistedAsync_WithValidToken_ShouldReturnFalse()
    {
        // Arrange
        var token = "valid-token";

        // Act
        var isBlacklisted = await _jwtService.IsTokenBlacklistedAsync(token);

        // Assert
        isBlacklisted.Should().BeFalse();
    }

    [Test]
    public void RefreshToken_Properties_ShouldWorkCorrectly()
    {
        // Arrange
        var refreshToken = new RefreshToken
        {
            Token = "test-token",
            UserId = "user-id",
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        // Act & Assert
        refreshToken.IsExpired.Should().BeFalse();
        refreshToken.IsRevoked.Should().BeFalse();
        refreshToken.IsActive.Should().BeTrue();

        // Test revocation
        refreshToken.Revoke("Test revocation");
        refreshToken.IsRevoked.Should().BeTrue();
        refreshToken.IsActive.Should().BeFalse();
        refreshToken.ReasonRevoked.Should().Be("Test revocation");
        refreshToken.RevokedAt.Should().NotBeNull();
    }

    [Test]
    public void RefreshToken_IsExpired_ShouldReturnTrueForExpiredToken()
    {
        // Arrange
        var refreshToken = new RefreshToken
        {
            Token = "test-token",
            UserId = "user-id",
            ExpiresAt = DateTime.UtcNow.AddDays(-1) // Expired yesterday
        };

        // Act & Assert
        refreshToken.IsExpired.Should().BeTrue();
        refreshToken.IsActive.Should().BeFalse();
    }
}
