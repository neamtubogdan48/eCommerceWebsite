using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;

namespace ECommerceWebsite.Services;

// Implements user profile workflows
public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;

    public UserService(IUserRepository userRepository, IPasswordHasherService passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    // Gets the user's profile
    public async Task<ServiceResult<UserProfileResponseDto>> GetProfileAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult<UserProfileResponseDto>.Fail("User not found.");
        }

        return ServiceResult<UserProfileResponseDto>.Ok(new UserProfileResponseDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role
        });
    }

    // Updates the user's profile and returns the updated details
    public async Task<ServiceResult<UserProfileResponseDto>> UpdateProfileAsync(
        int userId,
        UserProfileUpdateRequestDto request)
    {
        var currentUser = await _userRepository.GetByIdAsync(userId);
        if (currentUser is null)
        {
            return ServiceResult<UserProfileResponseDto>.Fail("User not found.");
        }

        var emailInUse = await _userRepository.EmailExistsForAnotherUserAsync(userId, request.Email);
        if (emailInUse)
        {
            return ServiceResult<UserProfileResponseDto>.Fail("Email already in use.");
        }

        var updated = await _userRepository.UpdateProfileAsync(userId, request.FirstName, request.LastName, request.Email, request.PhoneNumber);
        if (!updated)
        {
            return ServiceResult<UserProfileResponseDto>.Fail("User not found.");
        }

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult<UserProfileResponseDto>.Fail("User not found.");
        }

        return ServiceResult<UserProfileResponseDto>.Ok(new UserProfileResponseDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role
        });
    }

    // Changes the authenticated user's password
    public async Task<ServiceResult<bool>> ChangePasswordAsync(int userId, UserChangePasswordRequestDto request)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult<bool>.Fail("User not found.");
        }

        if (!_passwordHasher.VerifyPassword(user.PasswordHash, request.OldPassword))
        {
            return ServiceResult<bool>.Fail("Old password is incorrect.");
        }

        var newPasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        var updated = await _userRepository.UpdatePasswordAsync(userId, newPasswordHash);
        if (!updated)
        {
            return ServiceResult<bool>.Fail("Password update failed.");
        }

        return ServiceResult<bool>.Ok(true);
    }
}
