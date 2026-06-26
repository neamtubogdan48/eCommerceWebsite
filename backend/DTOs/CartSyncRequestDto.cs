namespace ECommerceWebsite.DTOs;

// Cart sync request
public sealed class CartSyncRequestDto
{
    public IReadOnlyList<CartSyncItemDto> Items { get; init; } = Array.Empty<CartSyncItemDto>();
}
