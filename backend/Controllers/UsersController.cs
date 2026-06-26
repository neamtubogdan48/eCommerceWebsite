using System.Security.Claims;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

// User profile endpoints
[ApiController]
[Route("api/[controller]")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // Gets the profile of the authenticated user
    [Authorize]
    [HttpGet("profile")]
    public async Task<ActionResult<UserProfileResponseDto>> GetProfile()
    {
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var result = await _userService.GetProfileAsync(userId);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Updates the profile of the authenticated user
    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateProfile(
        [FromBody] UserProfileUpdateRequestDto request)
    {
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var result = await _userService.UpdateProfileAsync(userId, request);
        if (!result.Success)
        {
            if (result.Error == "Email already in use.")
            {
                return BadRequest(new { error = result.Error });
            }

            return NotFound(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Changes the password of the authenticated user
    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] UserChangePasswordRequestDto request)
    {
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var result = await _userService.ChangePasswordAsync(userId, request);
        if (!result.Success)
        {
            if (result.Error == "Old password is incorrect.")
            {
                return BadRequest(new { error = result.Error });
            }

            return NotFound(new { error = result.Error });
        }

        return NoContent();
    }
}
