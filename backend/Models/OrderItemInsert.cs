namespace ECommerceWebsite.Models;

// Represents an order item to insert
public sealed class OrderItemInsert
{
    public int ProductId { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPriceAtPurchase { get; init; }
}
