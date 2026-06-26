using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// User change password request details
public sealed class UserChangePasswordRequestDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string OldPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string NewPassword { get; init; } = string.Empty;
}
