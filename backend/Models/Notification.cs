namespace ECommerceWebsite.Models;

// Represents a user notification entry
public sealed class Notification
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public string Message { get; init; } = string.Empty;
    public bool IsRead { get; init; }
    public DateTime CreatedAt { get; init; }
}
