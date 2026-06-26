using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// Login request details
public sealed class LoginRequestDto
{
    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    [StringLength(255)]
    public string Password { get; init; } = string.Empty;
}
