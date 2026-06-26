using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ECommerceWebsite.DTOs;

// Product creation request
public sealed class ProductCreateRequestDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string SerialNumber { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Brand { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Category { get; init; } = string.Empty;

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Description { get; init; } = string.Empty;

    [Range(0, 1000000000)]
    public decimal Price { get; init; }

    [Range(0, 100)]
    public int DiscountPercentage { get; init; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; init; }

    [Required]
    public IFormFile ImageFile { get; init; } = default!;
}
