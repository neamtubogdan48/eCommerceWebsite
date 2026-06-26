namespace ECommerceWebsite.DTOs;

// Discount code details
public sealed class DiscountCodeDto
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public int DiscountPercentage { get; init; }

    public DateTime? ExpiryDate { get; init; }

    public bool IsActive { get; init; }

    public bool CanCumulate { get; init; }
}