namespace ECommerceWebsite.DTOs;

// Order response details
public sealed class OrderResponseDto
{
    public int Id { get; init; }
    public DateTime OrderDate { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal ShippingCost { get; init; }
    public string ShippingAddress { get; init; } = string.Empty;
    public string? PromoCodeApplied { get; init; }
}
