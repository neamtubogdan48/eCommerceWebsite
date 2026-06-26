using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DiscountCodesController : ControllerBase
{
    private readonly IDiscountCodesService _discountCodesService;

    public DiscountCodesController(IDiscountCodesService discountCodesService)
    {
        _discountCodesService = discountCodesService;
    }

    // Admin: Gets a list of discount codes
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DiscountCodeDto>>> Get(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortOrder = null)
    {

        var result = await _discountCodesService.GetPagedAsync(pageNumber, pageSize, sortBy, sortOrder);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        var data = result.Data!;
        Response.Headers.Append("X-Total-Count", data.TotalCount.ToString());
        return Ok(data.Items);
    }

    // Admin: Gets a discount code by id
    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DiscountCodeDto>> GetById(int id)
    {
        var result = await _discountCodesService.GetByIdAsync(id);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Admin: Creates a new discount code
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<DiscountCodeDto>> Create([FromBody] DiscountCodeCreateRequestDto request)
    {
        var result = await _discountCodesService.CreateAsync(request);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    // Admin: Updates a discount code
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] DiscountCodeUpdateRequestDto request)
    {
        var result = await _discountCodesService.UpdateAsync(id, request);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return NoContent();
    }

    // Admin: Toggles the active status of a discount code
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/toggle-status")]
    public async Task<IActionResult> Disable(int id)
    {
        var result = await _discountCodesService.DisableAsync(id);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return NoContent();
    }

    // Validates a discount code and returns its details if valid 
    [AllowAnonymous]
    [HttpGet("validate/{code}")]
    public async Task<ActionResult<DiscountCodeDto>> Validate(string code)
    {
        var result = await _discountCodesService.ValidateAsync(code);
        if (!result.Success)
        {
            return NotFound(new { error = result.Error });
        }

        return Ok(result.Data);
    }
}