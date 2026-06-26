using ECommerceWebsite.Models;

namespace ECommerceWebsite.Repositories;

// Provides data access for cart items
public interface ICartRepository
{
    // Gets cart items for a user
    Task<IReadOnlyList<CartItem>> GetByUserAsync(int userId);

    // Adds or updates a cart item
    Task<bool> AddOrUpdateAsync(int userId, int productId, int quantity);

    // Removes a cart item
    Task<bool> RemoveAsync(int userId, int productId);

    // Clears all cart items for a user
    Task<bool> ClearAsync(int userId);

    // Replaces cart items using bulk insert
    Task<bool> ReplaceWithBulkAsync(int userId, IReadOnlyList<CartSyncItem> items);
}
