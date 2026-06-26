namespace ECommerceWebsite.Models;

// Represent shipping options
public sealed class ShippingOptions
{
    public decimal StandardShippingCost { get; init; } = 5m;
    public decimal FreeShippingThreshold { get; init; } = 40m;
}