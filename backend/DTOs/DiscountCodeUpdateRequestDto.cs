using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// Discount code update request
public sealed class DiscountCodeUpdateRequestDto
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Code { get; init; } = string.Empty;

    [Range(0, 100)]
    public int DiscountPercentage { get; init; }

    public DateTime? ExpiryDate { get; init; }
    public bool IsActive { get; init; }
    public bool CanCumulate { get; init; }
}