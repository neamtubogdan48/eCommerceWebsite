using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles discount code workflows
public interface IDiscountCodesService
{
    // Gets discount codes with paging
    Task<ServiceResult<PagedResult<DiscountCodeDto>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy = null,
        string? sortOrder = null);

    // Gets a discount code by id
    Task<ServiceResult<DiscountCodeDto>> GetByIdAsync(int id);

    // Validates a discount code
    Task<ServiceResult<DiscountCodeDto>> ValidateAsync(string code);

    // Creates a discount code
    Task<ServiceResult<DiscountCodeDto>> CreateAsync(DiscountCodeCreateRequestDto request);

    // Updates a discount code
    Task<ServiceResult<bool>> UpdateAsync(int id, DiscountCodeUpdateRequestDto request);

    // Disables a discount code
    Task<ServiceResult<bool>> DisableAsync(int id);
}