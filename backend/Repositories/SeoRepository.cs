using System.Data;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

public sealed class SeoRepository : ISeoRepository
{
    private readonly string _connectionString;

    public SeoRepository(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Gets active products for sitemap generation
    public async Task<IReadOnlyList<SitemapItemDto>> GetActiveProductsForSitemapAsync()
    {
        const string sql = @"
            SELECT Id, Name
            FROM dbo.[Products]
            WHERE IsActive = 1
            ORDER BY Id DESC";

        var items = new List<SitemapItemDto>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);

        while (await reader.ReadAsync())
        {
            var id = reader.GetInt32(reader.GetOrdinal("Id"));
            var nameOrdinal = reader.GetOrdinal("Name");
            var name = await reader.IsDBNullAsync(nameOrdinal) ? string.Empty : reader.GetString(nameOrdinal);
            items.Add(new SitemapItemDto(id, name));
        }

        return items;
    }
}
