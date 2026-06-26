using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;

namespace ECommerceWebsite.Services;

// Implements cart workflows
public sealed class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;

    public CartService(ICartRepository cartRepository)
    {
        _cartRepository = cartRepository;
    }

    // Gets cart items for a user
    public async Task<ServiceResult<IReadOnlyList<CartItemDto>>> GetAsync(int userId)
    {
        var items = await _cartRepository.GetByUserAsync(userId);
        var result = items.Select(MapToDto).ToList();

        return ServiceResult<IReadOnlyList<CartItemDto>>.Ok(result);
    }

    // Adds an item to the cart
    public async Task<ServiceResult<bool>> AddAsync(int userId, CartAddRequestDto request)
    {
        if (request.ProductId <= 0 || request.Quantity <= 0)
        {
            return ServiceResult<bool>.Fail("Invalid cart item");
        }

        var added = await _cartRepository.AddOrUpdateAsync(userId, request.ProductId, request.Quantity);
        if (!added)
        {
            return ServiceResult<bool>.Fail("Cart update failed");
        }

        return ServiceResult<bool>.Ok(true);
    }

    // Removes an item from the cart
    public async Task<ServiceResult<bool>> RemoveAsync(int userId, int productId)
    {
        if (productId <= 0)
        {
            return ServiceResult<bool>.Fail("Invalid product id");
        }

        var removed = await _cartRepository.RemoveAsync(userId, productId);
        if (!removed)
        {
            return ServiceResult<bool>.Fail("Cart item not found");
        }

        return ServiceResult<bool>.Ok(true);
    }

    // Clears all items from the cart
    public async Task<ServiceResult<bool>> ClearAsync(int userId)
    {
        var cleared = await _cartRepository.ClearAsync(userId);
        if (!cleared)
        {
            return ServiceResult<bool>.Fail("Cart clear failed");
        }

        return ServiceResult<bool>.Ok(true);
    }

    // Syncs cart items for a user
    public async Task<ServiceResult<bool>> SyncAsync(int userId, CartSyncRequestDto request)
    {
        if (request.Items.Any(item => item.ProductId <= 0 || item.Quantity <= 0))
        {
            return ServiceResult<bool>.Fail("Invalid cart item");
        }

        var normalizedItems = AggregateSyncItems(request.Items);
        var synced = await _cartRepository.ReplaceWithBulkAsync(userId, normalizedItems);
        if (!synced)
        {
            return ServiceResult<bool>.Fail("Cart sync failed");
        }

        return ServiceResult<bool>.Ok(true);
    }

    // Aggregates sync items and removes duplicates
    private static IReadOnlyList<CartSyncItem> AggregateSyncItems(IReadOnlyList<CartSyncItemDto> items)
    {
        if (items.Count == 0)
        {
            return Array.Empty<CartSyncItem>();
        }

        // Sum quantities for duplicate product ids
        var aggregated = new Dictionary<int, int>();
        foreach (var item in items)
        {
            if (aggregated.TryGetValue(item.ProductId, out var existing))
            {
                aggregated[item.ProductId] = existing + item.Quantity;
            }
            else
            {
                aggregated[item.ProductId] = item.Quantity;
            }
        }

        return aggregated
            .Select(entry => new CartSyncItem
            {
                ProductId = entry.Key,
                Quantity = entry.Value
            })
            .ToList();
    }

    // Maps a cart item to a DTO
    private static CartItemDto MapToDto(CartItem item)
    {
        return new CartItemDto
        {
            ProductId = item.ProductId,
            Name = item.Name,
            Brand = item.Brand,
            Category = item.Category,
            Price = item.Price,
            DiscountPercentage = item.DiscountPercentage,
            StockQuantity = item.StockQuantity,
            Quantity = item.Quantity,
            ImagePath = item.ImagePath
        };
    }
}
