using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles authentication workflows
public interface IAuthService
{
    // Registers a new user and returns an authentication response
    Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto request);

    // Authenticates a user and returns an authentication response
    Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request);
}
