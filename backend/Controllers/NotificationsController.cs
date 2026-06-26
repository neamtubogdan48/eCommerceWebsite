using System.Security.Claims;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationsService _notificationsService;

    public NotificationsController(INotificationsService notificationsService)
    {
        _notificationsService = notificationsService;
    }

    // Subscribes the user to notifications for a product
    [HttpPost("subscribe/{productId:int}")]
    public async Task<ActionResult> Subscribe(int productId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _notificationsService.SubscribeAsync(userId, productId);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new { success = true });
    }

    // Unsubscribes the user from notifications for a product
    [HttpDelete("subscribe/{productId:int}")]
    public async Task<ActionResult> Unsubscribe(int productId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _notificationsService.UnsubscribeAsync(userId, productId);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new { success = true });
    }

    // Checks whether a user is already subscribed to a product
    [HttpGet("subscribed/{productId:int}")]
    public async Task<ActionResult> IsSubscribed(int productId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _notificationsService.IsSubscribedAsync(userId, productId);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new { isSubscribed = result.Data });
    }

    // Gets notifications for a user
    [HttpGet("my-notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetMyNotifications()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _notificationsService.GetMyNotificationsAsync(userId);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Data ?? Array.Empty<NotificationDto>());
    }

    // Marks a notification as read
    [HttpPatch("{id:int}/mark-read")]
    public async Task<ActionResult> MarkRead(int id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _notificationsService.MarkReadAsync(userId, id);
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new { success = true });
    }

    // Reads the user id from claims
    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdValue, out userId);
    }
}