using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

// Product endpoints
[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    // Gets active products with paging and sorting
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductListItemDto>>> Get(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? brand = null,
        [FromQuery] string? category = null,
        [FromQuery] string? searchTerm = null)
    {
        var result = await _productService.GetPagedAsync(pageNumber, pageSize, sortBy, brand, category, searchTerm);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        var data = result.Data!;
        Response.Headers.Append("X-Total-Count", data.TotalCount.ToString());
        return Ok(data.Items);
    }

    // Gets all products for admin
    [Authorize(Roles = "Admin")]
    [HttpGet("admin")]
    public async Task<ActionResult<IReadOnlyList<ProductAdminListItemDto>>> GetAdmin(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? brand = null,
        [FromQuery] string? category = null,
        [FromQuery] string? searchTerm = null)
    {
        var result = await _productService.GetAllPagedAsync(pageNumber, pageSize, sortBy, brand, category, searchTerm);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        var data = result.Data!;
        Response.Headers.Append("X-Total-Count", data.TotalCount.ToString());
        return Ok(data.Items);
    }

    // Toggle active status for a product (Admin only)
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var result = await _productService.ToggleStatusAsync(id);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return NoContent();
    }

    // Gets a product by id
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponseDto>> GetById(int id)
    {
        var result = await _productService.GetByIdAsync(id);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Creates a new product
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ProductResponseDto>> Create([FromForm] ProductCreateRequestDto request)
    {
        var result = await _productService.CreateAsync(request);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Updates an existing product
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ProductResponseDto>> Update(
        int id,
        [FromForm] ProductUpdateRequestDto request)
    {
        var result = await _productService.UpdateAsync(id, request);
        if (!result.Success)
        {
            if (result.Error == "Product not found")
            {
                return NotFound(new { error = result.Error });
            }

            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Soft deletes a product
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _productService.SoftDeleteAsync(id);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return NoContent();
    }
}
