using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ECommerceWebsite.Services;

// Implements product workflows
public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly INotificationsRepository _notificationsRepository;
    private readonly IWebHostEnvironment _environment;

    // Initializes a new instance of the service
    public ProductService(
        IProductRepository productRepository,
        INotificationsRepository notificationsRepository,
        IWebHostEnvironment environment)
    {
        _productRepository = productRepository;
        _notificationsRepository = notificationsRepository;
        _environment = environment;
    }
    // Gets active products with paging, sorting, and optional filters
    public async Task<ServiceResult<PagedResult<ProductListItemDto>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm)
    {
        var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
        var normalizedPageSize = pageSize < 1 ? 20 : pageSize;

        if (normalizedPageSize > 100)
        {
            normalizedPageSize = 100;
        }

        var result = await _productRepository.GetActivePagedAsync(
            normalizedPageNumber,
            normalizedPageSize,
            sortBy,
            brand,
            category,
            searchTerm);

        var items = result.Items
            .Select(MapToListItem)
            .ToList();

        return ServiceResult<PagedResult<ProductListItemDto>>.Ok(new PagedResult<ProductListItemDto>
        {
            Items = items,
            TotalCount = result.TotalCount
        });
    }

    // Gets all products for admin
    public async Task<ServiceResult<PagedResult<ProductAdminListItemDto>>> GetAllPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm)
    {
        var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
        var normalizedPageSize = pageSize < 1 ? 20 : pageSize;
        
        if (normalizedPageSize > 100)
        {
            normalizedPageSize = 100;
        }

        var result = await _productRepository.GetAllPagedAsync(
            normalizedPageNumber,
            normalizedPageSize,
            sortBy,
            brand,
            category,
            searchTerm);

        var items = result.Items
            .Select(MapToAdminListItem)
            .ToList();

        return ServiceResult<PagedResult<ProductAdminListItemDto>>.Ok(new PagedResult<ProductAdminListItemDto>
        {
            Items = items,
            TotalCount = result.TotalCount
        });
    }

    // Gets a product by id
    public async Task<ServiceResult<ProductResponseDto>> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product is null)
        {
            return ServiceResult<ProductResponseDto>.Fail("Product not found");
        }

        return ServiceResult<ProductResponseDto>.Ok(MapToResponse(product));
    }

    // Creates a new product
    public async Task<ServiceResult<ProductResponseDto>> CreateAsync(ProductCreateRequestDto request)
    {
        if (request.ImageFile is null || request.ImageFile.Length == 0)
        {
            return ServiceResult<ProductResponseDto>.Fail("Image file is required");
        }

        var imagePath = await SaveImageAsync(request.ImageFile);
        var product = new Product
        {
            SerialNumber = request.SerialNumber,
            Name = request.Name,
            Brand = request.Brand,
            Category = request.Category,
            Description = request.Description,
            Price = request.Price,
            DiscountPercentage = request.DiscountPercentage,
            StockQuantity = request.StockQuantity,
            ImagePath = imagePath,
            IsActive = true
        };

        var productId = await _productRepository.CreateAsync(product);
        if (productId <= 0)
        {
            return ServiceResult<ProductResponseDto>.Fail("Product creation failed");
        }

        var created = await _productRepository.GetByIdAsync(productId);
        if (created is null)
        {
            return ServiceResult<ProductResponseDto>.Fail("Product creation failed");
        }

        return ServiceResult<ProductResponseDto>.Ok(MapToResponse(created));
    }

    // Updates an existing product
    public async Task<ServiceResult<ProductResponseDto>> UpdateAsync(int id, ProductUpdateRequestDto request)
    {
        var existing = await _productRepository.GetByIdAsync(id);
        if (existing is null)
        {
            return ServiceResult<ProductResponseDto>.Fail("Product not found");
        }

        var oldImagePath = existing.ImagePath;
        string? newImagePath = null;
        var imagePath = existing.ImagePath;
        // Replace the image if a new one was uploaded
        if (request.ImageFile is not null && request.ImageFile.Length > 0)
        {
            newImagePath = await SaveImageAsync(request.ImageFile);
            imagePath = newImagePath;
        }

        var product = new Product
        {
            Id = id,
            SerialNumber = request.SerialNumber,
            Name = request.Name,
            Brand = request.Brand,
            Category = request.Category,
            Description = request.Description,
            Price = request.Price,
            DiscountPercentage = request.DiscountPercentage,
            StockQuantity = request.StockQuantity,
            ImagePath = imagePath,
            IsActive = existing.IsActive
        };

        var updated = await _productRepository.UpdateAsync(product);
        if (!updated)
        {
            if (newImagePath is not null)
            {
                TryDeleteImage(newImagePath);
            }

            return ServiceResult<ProductResponseDto>.Fail("Product not found");
        }

        var stockRestocked = existing.StockQuantity == 0 && product.StockQuantity > 0;
        var priceDropped = product.Price < existing.Price;
        var discountAddedOrIncreased = product.DiscountPercentage > existing.DiscountPercentage;

        // Send one alert per update when restock or better pricing conditions are met
        if (stockRestocked || priceDropped || discountAddedOrIncreased)
        {
            var subscriberUserIds = await _notificationsRepository.GetSubscriberUserIdsAsync(product.Id);
            if (subscriberUserIds.Count > 0)
            {
                // Build notification text based on which condition is met
                var message = BuildProductAlertMessage(
                    product.Name,
                    stockRestocked,
                    priceDropped || discountAddedOrIncreased);

                await _notificationsRepository.CreateNotificationsAsync(subscriberUserIds, message);
            }
        }

        if (newImagePath is not null)
        {
            TryDeleteImage(oldImagePath);
        }

        var refreshed = await _productRepository.GetByIdAsync(id);
        if (refreshed is null)
        {
            return ServiceResult<ProductResponseDto>.Fail("Product not found");
        }

        return ServiceResult<ProductResponseDto>.Ok(MapToResponse(refreshed));
    }

    // Soft deletes a product
    public async Task<ServiceResult<bool>> SoftDeleteAsync(int id)
    {
        var deleted = await _productRepository.SoftDeleteAsync(id);
        if (!deleted)
        {
            return ServiceResult<bool>.Fail("Product not found");
        }

        return ServiceResult<bool>.Ok(true);
    }

    // Toggles a product active state
    public async Task<ServiceResult<bool>> ToggleStatusAsync(int id)
    {
        var toggled = await _productRepository.ToggleStatusAsync(id);
        if (!toggled)
        {
            return ServiceResult<bool>.Fail("Product not found");
        }

        return ServiceResult<bool>.Ok(true);
    }

    // Saves an uploaded image and returns the public path
    private async Task<string> SaveImageAsync(IFormFile imageFile)
    {
        var imagesRoot = GetImagesRoot();
        Directory.CreateDirectory(imagesRoot);
        // Use a random file name for image files
        var extension = Path.GetExtension(imageFile.FileName);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(imagesRoot, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await imageFile.CopyToAsync(stream);

        return $"/images/{fileName}";
    }

    // Deletes an image file by stored path
    private void TryDeleteImage(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return;
        }

        var fileName = Path.GetFileName(imagePath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var fullPath = Path.Combine(GetImagesRoot(), fileName);
        if (!File.Exists(fullPath))
        {
            return;
        }

        try
        {
            File.Delete(fullPath);
        }
        catch
        {
            // Ignore delete failures to avoid blocking updates
        }
    }

    // Resolves the images root folder
    private string GetImagesRoot()
    {
        return Path.Combine(_environment.ContentRootPath, "wwwroot", "images");
    }

    // Builds alert text shown to subscribed users when product conditions improve
    private static string BuildProductAlertMessage(string productName, bool restocked, bool betterPrice)
    {
        if (restocked && betterPrice)
        {
            return $"Product {productName} is now in stock and has a better price!";
        }

        if (restocked)
        {
            return $"Product {productName} is now in stock!";
        }

        return $"Product {productName} is now on sale!";
    }

    // Maps a product to a list item
    private static ProductListItemDto MapToListItem(Product product)
    {
        return new ProductListItemDto
        {
            Id = product.Id,
            SerialNumber = product.SerialNumber,
            Name = product.Name,
            Brand = product.Brand,
            Category = product.Category,
            Price = product.Price,
            DiscountPercentage = product.DiscountPercentage,
            StockQuantity = product.StockQuantity,
            ImagePath = product.ImagePath
        };
    }

    // Maps a product to an admin list item
    private static ProductAdminListItemDto MapToAdminListItem(Product product)
    {
        return new ProductAdminListItemDto
        {
            Id = product.Id,
            SerialNumber = product.SerialNumber,
            Name = product.Name,
            Brand = product.Brand,
            Category = product.Category,
            Price = product.Price,
            DiscountPercentage = product.DiscountPercentage,
            StockQuantity = product.StockQuantity,
            ImagePath = product.ImagePath,
            IsActive = product.IsActive
        };
    }

    // Maps a product to a response model
    private static ProductResponseDto MapToResponse(Product product)
    {
        return new ProductResponseDto
        {
            Id = product.Id,
            SerialNumber = product.SerialNumber,
            Name = product.Name,
            Brand = product.Brand,
            Category = product.Category,
            Description = product.Description,
            Price = product.Price,
            DiscountPercentage = product.DiscountPercentage,
            StockQuantity = product.StockQuantity,
            ImagePath = product.ImagePath,
            IsActive = product.IsActive
        };
    }
}
