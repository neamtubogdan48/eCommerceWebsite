using System.Security.Claims;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

// Order endpoints
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    // Creates an order from the current cart
    [HttpPost]
    public async Task<ActionResult<OrderResponseDto>> Create([FromBody] OrderCreateRequestDto request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _orderService.CreateAsync(userId, request);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    // Gets the current user's order history
    [HttpGet("my-orders")]
    public async Task<ActionResult<IReadOnlyList<OrderHistoryOrderDto>>> GetMyOrders(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _orderService.GetMyOrdersAsync(userId, pageNumber, pageSize);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        var data = result.Data!;
        Response.Headers.Append("X-Total-Count", data.TotalCount.ToString());
        return Ok(data.Items);
    }

    // Admin: Gets all orders across the platform
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<OrderAdminDto>>> GetAllOrdersForAdmin(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortOrder = null)
    {
        var result = await _orderService.GetAllOrdersAdminAsync(pageNumber, pageSize, sortBy, sortOrder);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        var data = result.Data!;
        Response.Headers.Append("X-Total-Count", data.TotalCount.ToString());
        return Ok(data.Items);
    }

    // Admin: Gets a single order by id
    [HttpGet("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<OrderHistoryOrderDto>> GetOrderById(int id)
    {
        var result = await _orderService.GetOrderByIdAsync(id);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        if (result.Data == null)
        {
            return NotFound();
        }

        return Ok(result.Data);
    }

    // Reads the user id from claims
    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdValue, out userId);
    }
}
