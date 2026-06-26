namespace ECommerceWebsite.Models;

// Represents a cart item payload for sync
public sealed class CartSyncItem
{
    public int ProductId { get; init; }
    public int Quantity { get; init; }
}
