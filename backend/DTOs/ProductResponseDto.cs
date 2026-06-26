namespace ECommerceWebsite.DTOs;

// Product response details
public sealed class ProductResponseDto
{
    public int Id { get; init; }
    public string SerialNumber { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Brand { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int DiscountPercentage { get; init; }
    public int StockQuantity { get; init; }
    public string ImagePath { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}
