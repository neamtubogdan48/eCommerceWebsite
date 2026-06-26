using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// Order creation request
public sealed class OrderCreateRequestDto
{
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string ShippingAddress { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerName { get; init; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 1)]
    [RegularExpression(@"^\d+$")]
    public string CustomerPhone { get; init; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string PaymentMethod { get; init; } = string.Empty;

    [StringLength(50)]
    public string? PromoCode { get; init; }
}
