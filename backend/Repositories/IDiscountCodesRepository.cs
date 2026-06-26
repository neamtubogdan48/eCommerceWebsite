using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using System.Data.Common;

namespace ECommerceWebsite.Repositories;

// Provides data access for discount codes
public interface IDiscountCodesRepository
{
    // Gets discount codes with paging
    Task<PagedResult<DiscountCode>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy = null,
        string? sortOrder = null);

    // Gets a discount code by id
    Task<DiscountCode?> GetByIdAsync(int id);

    // Gets a discount code by code without applying validity filters
    Task<DiscountCode?> GetByCodeAsync(string code);

    // Gets a valid discount code by string within an existing connection/transaction
    Task<DiscountCode?> GetValidByCodeAsync(DbConnection connection, DbTransaction? transaction, string code);

    // Creates a discount code
    Task<int> CreateAsync(DiscountCodeCreateRequestDto request);

    // Updates a discount code
    Task<bool> UpdateAsync(int id, DiscountCodeUpdateRequestDto request);

    // Disables a discount code
    Task<bool> DisableAsync(int id);
}