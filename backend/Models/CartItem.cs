namespace ECommerceWebsite.Models;

// Represents a cart item with product details
public sealed class CartItem
{
    public int ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Brand { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int DiscountPercentage { get; init; }
    public int StockQuantity { get; init; }
    public int Quantity { get; init; }
    public string ImagePath { get; init; } = string.Empty;
}
