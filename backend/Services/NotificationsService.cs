using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;

namespace ECommerceWebsite.Services;

// Implements notification and subscription workflows
public sealed class NotificationsService : INotificationsService
{
	private readonly INotificationsRepository _notificationsRepository;

	public NotificationsService(INotificationsRepository notificationsRepository)
	{
		_notificationsRepository = notificationsRepository;
	}

	// Subscribes the user to notifications for a product
	public async Task<ServiceResult<bool>> SubscribeAsync(int userId, int productId)
	{
		if (productId <= 0)
		{
			return ServiceResult<bool>.Fail("Invalid product id");
		}

		var subscribed = await _notificationsRepository.SubscribeAsync(userId, productId);
		if (!subscribed)
		{
			return ServiceResult<bool>.Fail("Product not found");
		}

		return ServiceResult<bool>.Ok(true);
	}

	// Unsubscribes the user from notifications for a product
	public async Task<ServiceResult<bool>> UnsubscribeAsync(int userId, int productId)
	{
		if (productId <= 0)
		{
			return ServiceResult<bool>.Fail("Invalid product id");
		}

		var unsubscribed = await _notificationsRepository.UnsubscribeAsync(userId, productId);
		if (!unsubscribed)
		{
			return ServiceResult<bool>.Fail("Subscription not found");
		}

		return ServiceResult<bool>.Ok(true);
	}

	// Checks whether a user is already subscribed to a product
	public async Task<ServiceResult<bool>> IsSubscribedAsync(int userId, int productId)
	{
		if (productId <= 0)
		{
			return ServiceResult<bool>.Fail("Invalid product id");
		}

		var subscribed = await _notificationsRepository.IsSubscribedAsync(userId, productId);
		return ServiceResult<bool>.Ok(subscribed);
	}

	// Gets notifications for a user
	public async Task<ServiceResult<IReadOnlyList<NotificationDto>>> GetMyNotificationsAsync(int userId)
	{
		var notifications = await _notificationsRepository.GetByUserAsync(userId);
		// Map entities to the response DTO shape expected by the frontend.
		var items = notifications
			.Select(MapToDto)
			.ToList();

		return ServiceResult<IReadOnlyList<NotificationDto>>.Ok(items);
	}

	// Marks a notification as read
	public async Task<ServiceResult<bool>> MarkReadAsync(int userId, int notificationId)
	{
		if (notificationId <= 0)
		{
			return ServiceResult<bool>.Fail("Invalid notification id");
		}

		// Only unread notifications owned by the user can be updated
		var updated = await _notificationsRepository.MarkReadAsync(userId, notificationId);
		if (!updated)
		{
			return ServiceResult<bool>.Fail("Notification not found");
		}

		return ServiceResult<bool>.Ok(true);
	}

	// Maps a notification entity to DTO
	private static NotificationDto MapToDto(Notification notification)
	{
		return new NotificationDto
		{
			Id = notification.Id,
			Message = notification.Message,
			IsRead = notification.IsRead,
			CreatedAt = notification.CreatedAt
		};
	}
}
