using System.Data;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

// Implements ADO.NET data access for notifications
public sealed class NotificationsRepository : INotificationsRepository
{
    private readonly string _connectionString;

    public NotificationsRepository(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Subscribes the user to notifications for a product
    public async Task<bool> SubscribeAsync(int userId, int productId)
    {
        const string sql = @"
            IF NOT EXISTS (SELECT 1 FROM dbo.[Products] WHERE Id = @ProductId)
            BEGIN
                SELECT CAST(0 AS bit);
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.[ProductSubscriptions] WHERE UserId = @UserId AND ProductId = @ProductId)
            BEGIN
                SELECT CAST(1 AS bit);
                RETURN;
            END

            INSERT INTO dbo.[ProductSubscriptions] (UserId, ProductId)
            VALUES (@UserId, @ProductId);

            SELECT CAST(1 AS bit);";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();

        return result is bool success && success;
    }

    // Removes the user subscription for a product
    public async Task<bool> UnsubscribeAsync(int userId, int productId)
    {
        const string sql = @"
            DELETE FROM dbo.[ProductSubscriptions]
            WHERE UserId = @UserId
              AND ProductId = @ProductId";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }

    // Checks whether the user is already subscribed to a product
    public async Task<bool> IsSubscribedAsync(int userId, int productId)
    {
        const string sql = @"
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.[ProductSubscriptions]
                WHERE UserId = @UserId
                  AND ProductId = @ProductId
            ) THEN 1 ELSE 0 END AS bit);";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();

        return result is bool success && success;
    }

    // Gets subscribed user ids for a product
    public async Task<IReadOnlyList<int>> GetSubscriberUserIdsAsync(int productId)
    {
        const string sql = @"
            SELECT UserId
            FROM dbo.[ProductSubscriptions]
            WHERE ProductId = @ProductId";

        var userIds = new List<int>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);

        while (await reader.ReadAsync())
        {
            userIds.Add(reader.GetInt32(0));
        }

        return userIds;
    }

    // Inserts the same notification text for multiple users
    public async Task<int> CreateNotificationsAsync(IReadOnlyList<int> userIds, string message)
    {
        if (userIds.Count == 0)
        {
            return 0;
        }

        const string sql = @"
            INSERT INTO dbo.[Notifications] (UserId, Message, IsRead, CreatedAt)
            VALUES (@UserId, @Message, 0, SYSUTCDATETIME());";

        var insertedCount = 0;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        var userIdParameter = command.Parameters.Add("@UserId", SqlDbType.Int);
        command.Parameters.Add("@Message", SqlDbType.NVarChar, 500).Value = message;

        await connection.OpenAsync();

        foreach (var userId in userIds)
        {
            userIdParameter.Value = userId;
            insertedCount += await command.ExecuteNonQueryAsync();
        }

        return insertedCount;
    }

    // Gets notifications for a user
    public async Task<IReadOnlyList<Notification>> GetByUserAsync(int userId)
    {
        const string sql = @"
            SELECT TOP 5 Id, UserId, Message, IsRead, CreatedAt
            FROM dbo.[Notifications]
            WHERE UserId = @UserId
            ORDER BY CreatedAt DESC, Id DESC";

        var items = new List<Notification>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);

        var idOrdinal = reader.GetOrdinal("Id");
        var userIdOrdinal = reader.GetOrdinal("UserId");
        var messageOrdinal = reader.GetOrdinal("Message");
        var isReadOrdinal = reader.GetOrdinal("IsRead");
        var createdAtOrdinal = reader.GetOrdinal("CreatedAt");

        while (await reader.ReadAsync())
        {
            items.Add(new Notification
            {
                Id = reader.GetInt32(idOrdinal),
                UserId = reader.GetInt32(userIdOrdinal),
                Message = reader.GetString(messageOrdinal),
                IsRead = reader.GetBoolean(isReadOrdinal),
                CreatedAt = reader.GetDateTime(createdAtOrdinal)
            });
        }

        return items;
    }

    // Marks a user's notification as read
    public async Task<bool> MarkReadAsync(int userId, int notificationId)
    {
        const string sql = @"
            UPDATE dbo.[Notifications]
            SET IsRead = 1
            WHERE Id = @NotificationId
              AND UserId = @UserId
              AND IsRead = 0";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@NotificationId", SqlDbType.Int).Value = notificationId;
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }
}
