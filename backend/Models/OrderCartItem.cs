namespace ECommerceWebsite.Models;

// Represents a cart item used during checkout
public sealed class OrderCartItem
{
    public int ProductId { get; init; }
    public int Quantity { get; init; }
    public decimal Price { get; init; }
    public int DiscountPercentage { get; init; }
    public int StockQuantity { get; init; }
    public bool IsActive { get; init; }
}
