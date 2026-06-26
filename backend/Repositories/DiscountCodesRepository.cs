using System.Data;
using System.Data.Common;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

// Implements ADO.NET data access for discount codes
public sealed class DiscountCodesRepository : IDiscountCodesRepository
{
    private readonly string _connectionString;

    public DiscountCodesRepository(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Gets discount codes with paging
    public async Task<PagedResult<DiscountCode>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy = null,
        string? sortOrder = null)
    {
        const string countSql = @"
            SELECT COUNT(*)
            FROM dbo.[DiscountCodes];";

        string orderByClause = "Id DESC";
        if (!string.IsNullOrEmpty(sortBy))
        {
            var direction = sortOrder?.ToUpperInvariant() == "ASC" ? "ASC" : "DESC";
            orderByClause = sortBy switch
            {
                "value" => $"DiscountPercentage {direction}, Id DESC",
                "expiry" => $"ExpiryDate {direction}, Id DESC",
                "newest" => "Id DESC",
                _ => "Id DESC"
            };
        }

        var sql = $@"
            SELECT Id, Code, DiscountPercentage, ExpiryDate, IsActive, CanCumulate
            FROM dbo.[DiscountCodes]
            ORDER BY {orderByClause}
            OFFSET ((@PageNumber - 1) * @PageSize) ROWS
            FETCH NEXT @PageSize ROWS ONLY;";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var countCommand = new SqlCommand(countSql, connection);
        var totalCount = (int?)(await countCommand.ExecuteScalarAsync()) ?? 0;

        var items = new List<DiscountCode>();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PageNumber", SqlDbType.Int).Value = pageNumber;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(MapDiscountCode(reader));
        }

        return new PagedResult<DiscountCode>
        {
            Items = items,
            TotalCount = totalCount
        };
    }

    // Gets a discount code by id
    public async Task<DiscountCode?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT Id, Code, DiscountPercentage, ExpiryDate, IsActive, CanCumulate
            FROM dbo.[DiscountCodes]
            WHERE Id = @Id;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return MapDiscountCode(reader);
    }

    // Gets a discount code by string
    public async Task<DiscountCode?> GetByCodeAsync(string code)
    {
        const string codeToken = "Code";
        var codeParameterName = "@" + codeToken;

        // Trim and compare in SQL
        string sql = $@"
            SELECT TOP (1) Id, Code, DiscountPercentage, ExpiryDate, IsActive, CanCumulate
            FROM dbo.[DiscountCodes]
            WHERE UPPER(LTRIM(RTRIM(Code))) = UPPER(LTRIM(RTRIM({codeParameterName})));";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(codeParameterName, SqlDbType.NVarChar, 50).Value = code;

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return MapDiscountCode(reader);
    }

    // Gets a valid discount code by string using the provided connection and transaction
    public async Task<DiscountCode?> GetValidByCodeAsync(DbConnection connection, DbTransaction? transaction, string code)
    {
        var sqlConnection = (SqlConnection)connection;
        var sqlTransaction = transaction is null ? null : (SqlTransaction)transaction;
        // Checkout asks for a code that is already trimmed, active, and not expired
        const string sql = @"
            SELECT TOP (1) Id, Code, DiscountPercentage, ExpiryDate, IsActive, CanCumulate
            FROM dbo.[DiscountCodes]
            WHERE UPPER(LTRIM(RTRIM(Code))) = UPPER(LTRIM(RTRIM(@Code)))
              AND IsActive = 1
              AND (ExpiryDate IS NULL OR ExpiryDate >= SYSUTCDATETIME());";

        await using var command = sqlTransaction is null
            ? new SqlCommand(sql, sqlConnection)
            : new SqlCommand(sql, sqlConnection, sqlTransaction);

        command.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return MapDiscountCode(reader);
    }

    // Creates a discount code
    public async Task<int> CreateAsync(DiscountCodeCreateRequestDto request)
    {
        const string sql = @"
            INSERT INTO dbo.[DiscountCodes] (Code, DiscountPercentage, ExpiryDate, IsActive, CanCumulate)
            VALUES (@Code, @DiscountPercentage, @ExpiryDate, @IsActive, @CanCumulate);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = request.Code.Trim();
        command.Parameters.Add("@DiscountPercentage", SqlDbType.Int).Value = request.DiscountPercentage;
        command.Parameters.Add("@ExpiryDate", SqlDbType.DateTime).Value =
            request.ExpiryDate.HasValue ? request.ExpiryDate.Value : DBNull.Value;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = request.IsActive;
        command.Parameters.Add("@CanCumulate", SqlDbType.Bit).Value = request.CanCumulate;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return result is null ? 0 : Convert.ToInt32(result);
    }

    // Updates a discount code
    public async Task<bool> UpdateAsync(int id, DiscountCodeUpdateRequestDto request)
    {
        const string sql = @"
            UPDATE dbo.[DiscountCodes]
            SET Code = @Code,
                DiscountPercentage = @DiscountPercentage,
                ExpiryDate = @ExpiryDate,
                IsActive = @IsActive,
                CanCumulate = @CanCumulate
            WHERE Id = @Id;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = request.Code.Trim();
        command.Parameters.Add("@DiscountPercentage", SqlDbType.Int).Value = request.DiscountPercentage;
        command.Parameters.Add("@ExpiryDate", SqlDbType.DateTime).Value =
            request.ExpiryDate.HasValue ? request.ExpiryDate.Value : DBNull.Value;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = request.IsActive;
        command.Parameters.Add("@CanCumulate", SqlDbType.Bit).Value = request.CanCumulate;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    // Toggles a discount code's active status
    public async Task<bool> DisableAsync(int id)
    {
        const string sql = @"
            UPDATE dbo.[DiscountCodes]
            SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END
            WHERE Id = @Id;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    // Maps a database row to a discount code model
    private static DiscountCode MapDiscountCode(SqlDataReader reader)
    {
        return new DiscountCode
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Code = reader.GetString(reader.GetOrdinal("Code")),
            DiscountPercentage = reader.GetInt32(reader.GetOrdinal("DiscountPercentage")),
            ExpiryDate = reader.IsDBNull(reader.GetOrdinal("ExpiryDate"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("ExpiryDate")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CanCumulate = reader.GetBoolean(reader.GetOrdinal("CanCumulate"))
        };
    }
}