using System.Data;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

// Implements ADO.NET data access for cart items
public sealed class CartRepository : ICartRepository
{
    private readonly string _connectionString;

    public CartRepository(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Gets cart items for a user
    public async Task<IReadOnlyList<CartItem>> GetByUserAsync(int userId)
    {
        const string sql = @"
            SELECT c.ProductId, c.Quantity, p.Name, p.Brand, p.Category, p.Price, p.DiscountPercentage, p.StockQuantity, p.ImagePath
            FROM dbo.[CartItems] c
            INNER JOIN dbo.[Products] p ON p.Id = c.ProductId
            WHERE c.UserId = @UserId
              AND p.IsActive = 1
            ORDER BY p.Name";

        var items = new List<CartItem>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            items.Add(MapCartItem(reader));
        }

        return items;
    }

    // Adds or updates a cart item
    public async Task<bool> AddOrUpdateAsync(int userId, int productId, int quantity)
    {
        const string sql = @"
            IF EXISTS (SELECT 1 FROM dbo.[CartItems] WHERE UserId = @UserId AND ProductId = @ProductId)
            BEGIN
                UPDATE dbo.[CartItems]
                SET Quantity = Quantity + @Quantity
                WHERE UserId = @UserId AND ProductId = @ProductId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.[CartItems] (UserId, ProductId, Quantity)
                VALUES (@UserId, @ProductId, @Quantity);
            END;
            SELECT 1;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        command.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();

        return result is not null;
    }

    // Removes a cart item
    public async Task<bool> RemoveAsync(int userId, int productId)
    {
        const string sql = @"
            DELETE FROM dbo.[CartItems]
            WHERE UserId = @UserId AND ProductId = @ProductId";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }

    // Clears all cart items for a user
    public async Task<bool> ClearAsync(int userId)
    {
        const string sql = @"
            DELETE FROM dbo.[CartItems]
            WHERE UserId = @UserId";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
        return true;
    }

    // Replaces cart items using bulk insert
    public async Task<bool> ReplaceWithBulkAsync(int userId, IReadOnlyList<CartSyncItem> items)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            var deleteCommand = new SqlCommand(
                "DELETE FROM dbo.[CartItems] WHERE UserId = @UserId",
                connection,
                (SqlTransaction)transaction);
            deleteCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            await deleteCommand.ExecuteNonQueryAsync();

            if (items.Count > 0)
            {
                // Use bulk insert to replace the cart items efficiently
                var dataTable = new DataTable();
                dataTable.Columns.Add("UserId", typeof(int));
                dataTable.Columns.Add("ProductId", typeof(int));
                dataTable.Columns.Add("Quantity", typeof(int));

                foreach (var item in items)
                {
                    dataTable.Rows.Add(userId, item.ProductId, item.Quantity);
                }

                using var bulkCopy = new SqlBulkCopy(
                    connection,
                    SqlBulkCopyOptions.CheckConstraints,
                    (SqlTransaction)transaction)
                {
                    DestinationTableName = "dbo.[CartItems]"
                };

                bulkCopy.ColumnMappings.Add("UserId", "UserId");
                bulkCopy.ColumnMappings.Add("ProductId", "ProductId");
                bulkCopy.ColumnMappings.Add("Quantity", "Quantity");

                await bulkCopy.WriteToServerAsync(dataTable);
            }

            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Maps the current row into a cart item instance
    private static CartItem MapCartItem(SqlDataReader reader)
    {
        return new CartItem
        {
            ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
            Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Brand = reader.GetString(reader.GetOrdinal("Brand")),
            Category = reader.GetString(reader.GetOrdinal("Category")),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            DiscountPercentage = reader.GetInt32(reader.GetOrdinal("DiscountPercentage")),
            StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity")),
            ImagePath = reader.GetString(reader.GetOrdinal("ImagePath"))
        };
    }
}
