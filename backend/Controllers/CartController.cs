using System.Security.Claims;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

// Cart endpoints
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    // Gets cart items for the authenticated user
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CartItemDto>>> Get()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _cartService.GetAsync(userId);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Data ?? Array.Empty<CartItemDto>());
    }

    // Adds an item to the cart
    [HttpPost]
    public async Task<IActionResult> Add([FromBody] CartAddRequestDto request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _cartService.AddAsync(userId, request);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok();
    }

    // Deletes an item from the cart
    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Delete(int productId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _cartService.RemoveAsync(userId, productId);
        if (!result.Success)
        {
            if (result.Error == "Cart item not found")
            {
                return NotFound(new { error = result.Error });
            }

            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }

    // Clears the cart for the authenticated user
    [HttpDelete]
    public async Task<IActionResult> Clear()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _cartService.ClearAsync(userId);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }

    // Syncs cart items for the authenticated user
    [HttpPost("sync")]
    public async Task<IActionResult> Sync([FromBody] CartSyncRequestDto request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _cartService.SyncAsync(userId, request);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }

    // Reads the user id from claims
    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdValue, out userId);
    }
}
