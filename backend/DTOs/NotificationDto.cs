namespace ECommerceWebsite.DTOs;

// Notification payload 
public sealed class NotificationDto
{
    public int Id { get; init; }
    public string Message { get; init; } = string.Empty;
    public bool IsRead { get; init; }
    public DateTime CreatedAt { get; init; }
}
