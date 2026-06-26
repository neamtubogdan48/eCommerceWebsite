using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles user profile workflows
public interface IUserService
{
    // Gets the user's profile
    Task<ServiceResult<UserProfileResponseDto>> GetProfileAsync(int userId);

    // Updates the user's profile and returns the updated details
    Task<ServiceResult<UserProfileResponseDto>> UpdateProfileAsync(int userId, UserProfileUpdateRequestDto request);

    // Changes the authenticated user's password
    Task<ServiceResult<bool>> ChangePasswordAsync(int userId, UserChangePasswordRequestDto request);
}
