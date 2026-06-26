using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles product workflows
public interface IProductService
{
    // Gets active products with sorting, and optional filters
    Task<ServiceResult<PagedResult<ProductListItemDto>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm);

    // Gets all products for admin with optional filters/search
    Task<ServiceResult<PagedResult<ProductAdminListItemDto>>> GetAllPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm);

    // Gets a product by id
    Task<ServiceResult<ProductResponseDto>> GetByIdAsync(int id);

    // Creates a new product
    Task<ServiceResult<ProductResponseDto>> CreateAsync(ProductCreateRequestDto request);

    // Updates an existing product
    Task<ServiceResult<ProductResponseDto>> UpdateAsync(int id, ProductUpdateRequestDto request);

    // Soft deletes a product
    Task<ServiceResult<bool>> SoftDeleteAsync(int id);

    // Toggles the active status of a product
    Task<ServiceResult<bool>> ToggleStatusAsync(int id);
}
