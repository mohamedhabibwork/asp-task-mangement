using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskApplication.Server.DTOs.Auth;
using TaskApplication.Server.DTOs.Common;
using TaskApplication.Core.Entities;
using TaskApplication.Core.Interfaces;

namespace TaskApplication.Server.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtService _jwtService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtService jwtService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IAuditService auditService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
            {
                return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("User with this email already exists"));
            }

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("Failed to create user", errors));
            }

            // Add user to default role
            await _userManager.AddToRoleAsync(user, "User");

            // Generate tokens
            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = _jwtService.GenerateAccessToken(user, roles);
            var refreshToken = _jwtService.GenerateRefreshToken(user.Id);

            // Save refresh token
            var refreshTokenRepository = _unitOfWork.Repository<RefreshToken>();
            await refreshTokenRepository.AddAsync(refreshToken);
            await _unitOfWork.SaveChangesAsync();

            var authResponse = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken.Token,
                AccessTokenExpiration = DateTime.UtcNow.AddMinutes(15),
                RefreshTokenExpiration = refreshToken.ExpiresAt,
                User = _mapper.Map<UserDto>(user)
            };

            return Ok(ApiResponse<AuthResponse>.SuccessResponse(authResponse, "User registered successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<AuthResponse>.ErrorResponse("An error occurred during registration"));
        }
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login([FromBody] LoginRequest request)
    {
        try
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("Invalid email or password"));
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                {
                    return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("Account is locked due to multiple failed login attempts"));
                }
                
                return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("Invalid email or password"));
            }

            // Generate tokens
            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = _jwtService.GenerateAccessToken(user, roles);
            var refreshToken = _jwtService.GenerateRefreshToken(user.Id);

            // Revoke old refresh tokens and save new one
            var refreshTokenRepository = _unitOfWork.Repository<RefreshToken>();
            var oldTokens = await refreshTokenRepository.FindAsync(rt => rt.UserId == user.Id);
            foreach (var token in oldTokens)
            {
                token.Revoke("Replaced by new token", refreshToken.Token);
                await refreshTokenRepository.UpdateAsync(token);
            }

            await refreshTokenRepository.AddAsync(refreshToken);
            await _unitOfWork.SaveChangesAsync();

            var authResponse = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken.Token,
                AccessTokenExpiration = DateTime.UtcNow.AddMinutes(15),
                RefreshTokenExpiration = refreshToken.ExpiresAt,
                User = _mapper.Map<UserDto>(user)
            };

            return Ok(ApiResponse<AuthResponse>.SuccessResponse(authResponse, "Login successful"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<AuthResponse>.ErrorResponse("An error occurred during login"));
        }
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var refreshTokenRepository = _unitOfWork.Repository<RefreshToken>();
            var refreshToken = await refreshTokenRepository.FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

            if (refreshToken == null || !refreshToken.IsActive)
            {
                return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("Invalid refresh token"));
            }

            var user = await _userManager.FindByIdAsync(refreshToken.UserId);
            if (user == null)
            {
                return BadRequest(ApiResponse<AuthResponse>.ErrorResponse("Invalid refresh token"));
            }

            // Generate new tokens
            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = _jwtService.GenerateAccessToken(user, roles);
            var newRefreshToken = _jwtService.GenerateRefreshToken(user.Id);

            // Revoke old refresh token and save new one
            refreshToken.Revoke("Replaced by new token", newRefreshToken.Token);
            await refreshTokenRepository.UpdateAsync(refreshToken);
            await refreshTokenRepository.AddAsync(newRefreshToken);
            await _unitOfWork.SaveChangesAsync();

            var authResponse = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = newRefreshToken.Token,
                AccessTokenExpiration = DateTime.UtcNow.AddMinutes(15),
                RefreshTokenExpiration = newRefreshToken.ExpiresAt,
                User = _mapper.Map<UserDto>(user)
            };

            return Ok(ApiResponse<AuthResponse>.SuccessResponse(authResponse, "Token refreshed successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<AuthResponse>.ErrorResponse("An error occurred during token refresh"));
        }
    }

    [HttpPost("revoke-token")]
    public async Task<ActionResult<ApiResponse>> RevokeToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var refreshTokenRepository = _unitOfWork.Repository<RefreshToken>();
            var refreshToken = await refreshTokenRepository.FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

            if (refreshToken == null)
            {
                return BadRequest(ApiResponse.ErrorResponse("Invalid refresh token"));
            }

            refreshToken.Revoke("Revoked by user");
            await refreshTokenRepository.UpdateAsync(refreshToken);
            await _unitOfWork.SaveChangesAsync();

            return Ok(ApiResponse.SuccessResponse("Token revoked successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.ErrorResponse("An error occurred during token revocation"));
        }
    }
}
