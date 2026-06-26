using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Services;

// Implements authentication workflows with ADO.NET repositories
public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
        IOptions<JwtOptions> jwtOptions)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _jwtOptions = jwtOptions.Value;
    }

    // Registers a new user and returns an authentication response
    public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto request)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser is not null)
        {
            return ServiceResult<AuthResponseDto>.Fail("Email already registered.");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var userId = await _userRepository.CreateAsync(
            request.FirstName,
            request.LastName,
            request.Email,
            passwordHash,
            request.PhoneNumber);

        if (userId <= 0)
        {
            return ServiceResult<AuthResponseDto>.Fail("Registration failed.");
        }

        var createdUser = await _userRepository.GetByIdAsync(userId);
        if (createdUser is null)
        {
            return ServiceResult<AuthResponseDto>.Fail("Registration failed.");
        }

        return ServiceResult<AuthResponseDto>.Ok(CreateAuthResponse(createdUser));
    }

    // Authenticates a user and returns an authentication response
    public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user is null)
        {
            return FailInvalidCredentials();
        }

        if (!_passwordHasher.VerifyPassword(user.PasswordHash, request.Password))
        {
            return FailInvalidCredentials();
        }

        return ServiceResult<AuthResponseDto>.Ok(CreateAuthResponse(user));
    }

    // Builds a failure result for invalid credentials
    private static ServiceResult<AuthResponseDto> FailInvalidCredentials()
    {
        return ServiceResult<AuthResponseDto>.Fail("Invalid credentials.");
    }

    // Creates the authentication response for the specified user
    private AuthResponseDto CreateAuthResponse(User user)
    {
        var token = _jwtTokenService.GenerateToken(user.Id, user.Email, user.Role);
        return new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes),
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role
        };
    }
}
