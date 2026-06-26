using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;

namespace ECommerceWebsite.Services;

// Implements discount code workflows
public sealed class DiscountCodesService : IDiscountCodesService
{
	private const string DiscountCodeNotFoundError = "Discount code not found";

	private readonly IDiscountCodesRepository _discountCodesRepository;

	public DiscountCodesService(IDiscountCodesRepository discountCodesRepository)
	{
		_discountCodesRepository = discountCodesRepository;
	}

	// Gets discount codes
	public async Task<ServiceResult<PagedResult<DiscountCodeDto>>> GetPagedAsync(
		int pageNumber,
		int pageSize,
		string? sortBy = null,
		string? sortOrder = null)
	{
		var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
		var normalizedPageSize = pageSize < 1 ? 10 : pageSize;
		if (normalizedPageSize > 100)
		{
			normalizedPageSize = 100;
		}

		var result = await _discountCodesRepository.GetPagedAsync(normalizedPageNumber, normalizedPageSize, sortBy, sortOrder);
		var items = result.Items.Select(MapToDto).ToList();

		return ServiceResult<PagedResult<DiscountCodeDto>>.Ok(new PagedResult<DiscountCodeDto>
		{
			Items = items,
			TotalCount = result.TotalCount
		});
	}

	// Gets a discount code by id
	public async Task<ServiceResult<DiscountCodeDto>> GetByIdAsync(int id)
	{
		var item = await _discountCodesRepository.GetByIdAsync(id);
		if (item is null)
		{
			return ServiceResult<DiscountCodeDto>.Fail(DiscountCodeNotFoundError);
		}

		return ServiceResult<DiscountCodeDto>.Ok(MapToDto(item));
	}

	// Validates a discount code
	public async Task<ServiceResult<DiscountCodeDto>> ValidateAsync(string code)
	{
		var item = await _discountCodesRepository.GetByCodeAsync(code);
		if (item is null)
		{
			return ServiceResult<DiscountCodeDto>.Fail("Promo code is invalid");
		}

		if (!item.IsActive)
		{
			return ServiceResult<DiscountCodeDto>.Fail("Promo code is invalid");
		}

		// Expired codes are rejected even if the code text still exists.
		if (item.ExpiryDate.HasValue && item.ExpiryDate.Value < DateTime.UtcNow)
		{
			return ServiceResult<DiscountCodeDto>.Fail("Promo code is expired");
		}

		return ServiceResult<DiscountCodeDto>.Ok(MapToDto(item));
	}

	// Creates a discount code
	public async Task<ServiceResult<DiscountCodeDto>> CreateAsync(DiscountCodeCreateRequestDto request)
	{
		var newId = await _discountCodesRepository.CreateAsync(request);
		if (newId <= 0)
		{
			return ServiceResult<DiscountCodeDto>.Fail("Promo code creation failed");
		}

		var created = await _discountCodesRepository.GetByIdAsync(newId);
		if (created is null)
		{
			return ServiceResult<DiscountCodeDto>.Fail("Promo code creation failed");
		}

		return ServiceResult<DiscountCodeDto>.Ok(MapToDto(created));
	}

	// Updates a discount code
	public async Task<ServiceResult<bool>> UpdateAsync(int id, DiscountCodeUpdateRequestDto request)
	{
		var updated = await _discountCodesRepository.UpdateAsync(id, request);
		if (!updated)
		{
			return ServiceResult<bool>.Fail(DiscountCodeNotFoundError);
		}

		return ServiceResult<bool>.Ok(true);
	}

	// Toggles a discount code's active status
	public async Task<ServiceResult<bool>> DisableAsync(int id)
	{
		var disabled = await _discountCodesRepository.DisableAsync(id);
		if (!disabled)
		{
			return ServiceResult<bool>.Fail(DiscountCodeNotFoundError);
		}

		return ServiceResult<bool>.Ok(true);
	}

	// Maps a discount code model to DTO
	private static DiscountCodeDto MapToDto(DiscountCode item)
	{
		return new DiscountCodeDto
		{
			Id = item.Id,
			Code = item.Code,
			DiscountPercentage = item.DiscountPercentage,
			ExpiryDate = item.ExpiryDate,
			IsActive = item.IsActive,
			CanCumulate = item.CanCumulate
		};
	}
}
