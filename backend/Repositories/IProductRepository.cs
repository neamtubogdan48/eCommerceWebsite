using ECommerceWebsite.Models;

namespace ECommerceWebsite.Repositories;

// Provides data access for products
public interface IProductRepository
{
    // Gets active products with paging, sorting, and optional filters
    Task<PagedResult<Product>> GetActivePagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm);

    // Gets all products for admin
    Task<IReadOnlyList<Product>> GetAllAsync();

    // Gets all products for admin with paging and optional filters
    Task<PagedResult<Product>> GetAllPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm);

    // Gets a product by id
    Task<Product?> GetByIdAsync(int productId);

    // Creates a new product and returns the new id
    Task<int> CreateAsync(Product product);

    // Updates an existing product
    Task<bool> UpdateAsync(Product product);

    // Soft deletes a product by id
    Task<bool> SoftDeleteAsync(int productId);

    // Toggles IsActive for a product (1->0 or 0->1)
    Task<bool> ToggleStatusAsync(int productId);
}
