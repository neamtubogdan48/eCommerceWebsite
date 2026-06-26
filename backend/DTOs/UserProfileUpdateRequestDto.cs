using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// User profile update request details
public sealed class UserProfileUpdateRequestDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(255, MinimumLength = 1)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 1)]
    [RegularExpression(@"^\d+$")]
    public string PhoneNumber { get; init; } = string.Empty;
}
