namespace ECommerceWebsite.Models;

// Represents an order history item
public sealed class OrderHistoryItem
{
    public int ProductId { get; init; }
    public string Brand { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPriceAtPurchase { get; init; }
    public string ImagePath { get; init; } = string.Empty;
}
