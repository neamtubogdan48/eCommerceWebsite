using ECommerceWebsite.Models;
using System.Data.Common;

namespace ECommerceWebsite.Repositories;

// Provides data access for orders
public interface IOrderRepository
{
    // Gets cart items with product pricing and stock for checkout
    Task<IReadOnlyList<OrderCartItem>> GetCartItemsForCheckoutAsync(
        DbConnection connection,
        DbTransaction transaction,
        int userId);

    // Creates an order and returns the new id
    Task<int> CreateOrderAsync(
        DbConnection connection,
        DbTransaction transaction,
        int userId,
        decimal totalAmount,
        decimal shippingCost,
        string? promoCodeApplied,
        string shippingAddress,
        string paymentMethod,
        string customerName,
        string customerPhone,
        DateTime orderDate);

    // Inserts order items
    Task AddOrderItemsAsync(
        DbConnection connection,
        DbTransaction transaction,
        int orderId,
        IReadOnlyList<OrderItemInsert> items);

    // Decreases product stock for an order item
    Task<bool> DecreaseStockAsync(
        DbConnection connection,
        DbTransaction transaction,
        int productId,
        int quantity);

    // Clears the cart for a user
    Task ClearCartAsync(
        DbConnection connection,
        DbTransaction transaction,
        int userId);

    // Gets all orders and items for a user
    Task<PagedResult<OrderHistoryOrder>> GetOrdersByUserIdAsync(
        DbConnection connection,
        int userId,
        int pageNumber,
        int pageSize);

    // Gets a single order with items by order id
    Task<OrderHistoryOrder?> GetOrderByIdAsync(
        DbConnection connection,
        int orderId);

    // Gets all orders across the platform for admin view
    Task<PagedResult<OrderAdmin>> GetAllOrdersAdminAsync(
        DbConnection connection,
        int pageNumber,
        int pageSize,
        string? sortBy = null,
        string? sortOrder = null);
}
