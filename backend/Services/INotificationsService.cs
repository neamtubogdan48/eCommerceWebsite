using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

// Handles notification and subscription workflows
public interface INotificationsService
{
    // Subscribes the user to alerts for a product
    Task<ServiceResult<bool>> SubscribeAsync(int userId, int productId);

    // Unsubscribes the user from alerts for a product
    Task<ServiceResult<bool>> UnsubscribeAsync(int userId, int productId);

    // Checks whether the current user is already subscribed to alerts for a product
    Task<ServiceResult<bool>> IsSubscribedAsync(int userId, int productId);

    // Gets notifications for the current user
    Task<ServiceResult<IReadOnlyList<NotificationDto>>> GetMyNotificationsAsync(int userId);

    // Marks a notification as read
    Task<ServiceResult<bool>> MarkReadAsync(int userId, int notificationId);
}
