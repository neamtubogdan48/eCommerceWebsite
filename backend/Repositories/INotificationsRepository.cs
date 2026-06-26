using ECommerceWebsite.Models;

namespace ECommerceWebsite.Repositories;

// Provides data access for subscriptions and notifications
public interface INotificationsRepository
{
    Task<bool> SubscribeAsync(int userId, int productId);
    Task<bool> UnsubscribeAsync(int userId, int productId);
    Task<bool> IsSubscribedAsync(int userId, int productId);
    Task<IReadOnlyList<int>> GetSubscriberUserIdsAsync(int productId);
    Task<int> CreateNotificationsAsync(IReadOnlyList<int> userIds, string message);
    Task<IReadOnlyList<Notification>> GetByUserAsync(int userId);
    Task<bool> MarkReadAsync(int userId, int notificationId);
}
