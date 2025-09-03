namespace TaskApplication.Server.DTOs.Auth;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    
    public string RefreshToken { get; set; } = string.Empty;
    
    public DateTime AccessTokenExpiration { get; set; }
    
    public DateTime RefreshTokenExpiration { get; set; }
    
    public UserDto User { get; set; } = null!;
}

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string FirstName { get; set; } = string.Empty;
    
    public string LastName { get; set; } = string.Empty;
    
    public string FullName { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; }
}
