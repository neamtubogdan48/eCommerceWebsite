using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles cart workflows
public interface ICartService
{
    // Gets cart items for a user
    Task<ServiceResult<IReadOnlyList<CartItemDto>>> GetAsync(int userId);

    // Adds an item to the cart
    Task<ServiceResult<bool>> AddAsync(int userId, CartAddRequestDto request);

    // Removes an item from the cart
    Task<ServiceResult<bool>> RemoveAsync(int userId, int productId);

    // Clears all items from the cart
    Task<ServiceResult<bool>> ClearAsync(int userId);

    // Syncs cart items for a user
    Task<ServiceResult<bool>> SyncAsync(int userId, CartSyncRequestDto request);
}
