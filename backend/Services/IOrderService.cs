using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles order workflows
public interface IOrderService
{
    // Creates an order from the current cart
    Task<ServiceResult<OrderResponseDto>> CreateAsync(int userId, OrderCreateRequestDto request);

    // Gets all orders for a user
    Task<ServiceResult<PagedResult<OrderHistoryOrderDto>>> GetMyOrdersAsync(
        int userId,
        int pageNumber,
        int pageSize);

    // Gets all orders across the platform
    Task<ServiceResult<PagedResult<OrderAdminDto>>> GetAllOrdersAdminAsync(
        int pageNumber,
        int pageSize,
        string? sortBy = null,
        string? sortOrder = null);

    // Gets a single order by id
    Task<ServiceResult<OrderHistoryOrderDto?>> GetOrderByIdAsync(int orderId);
}
