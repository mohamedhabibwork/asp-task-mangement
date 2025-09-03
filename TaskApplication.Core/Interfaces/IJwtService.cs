using System.Security.Claims;
using TaskApplication.Core.Entities;

namespace TaskApplication.Core.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(ApplicationUser user, IList<string> roles);
    RefreshToken GenerateRefreshToken(string userId);
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    string? GetUserIdFromToken(string token);
    Task<bool> IsTokenBlacklistedAsync(string token);
    Task BlacklistTokenAsync(string token, DateTime expiration);
}
