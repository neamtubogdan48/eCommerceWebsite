namespace ECommerceWebsite.Models;

// Represents an order with its items
public sealed class OrderHistoryOrder
{
    public int Id { get; init; }
    public DateTime OrderDate { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal ShippingCost { get; init; }
    public string ShippingAddress { get; init; } = string.Empty;
    public string PaymentMethod { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string? PromoCodeApplied { get; init; }
    public List<OrderHistoryItem> Items { get; } = new();
}
