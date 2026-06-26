namespace ECommerceWebsite.DTOs;

// Admin view for global orders
public sealed class OrderAdminDto
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public string UserEmail { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal ShippingCost { get; init; }
    public string PaymentMethod { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string? PromoCodeApplied { get; init; }
}
