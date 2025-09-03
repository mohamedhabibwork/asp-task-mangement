using System.ComponentModel.DataAnnotations;

namespace TaskApplication.Server.DTOs.Auth;

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
