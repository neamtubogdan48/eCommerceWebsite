using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// Discount code creation request
public sealed class DiscountCodeCreateRequestDto
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Code { get; init; } = string.Empty;

    [Range(0, 100)]
    public int DiscountPercentage { get; init; }
    
    public DateTime? ExpiryDate { get; init; }
    public bool IsActive { get; init; } = true;
    public bool CanCumulate { get; init; } = true;
}