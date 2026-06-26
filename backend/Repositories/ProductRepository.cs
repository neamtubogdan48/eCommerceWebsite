using System.Data;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

// Implements ADO.NET data access for products
public sealed class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Gets active products with paging, sorting, and optional filters
    public async Task<PagedResult<Product>> GetActivePagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm)
    {
        var orderBy = BuildOrderBy(sortBy, allowNewest: false);

                var countSql = @"
                        SELECT COUNT(*)
                        FROM dbo.[Products]
                        WHERE IsActive = 1
                            AND (@Brand IS NULL OR Brand = @Brand)
                            AND (@Category IS NULL OR Category = @Category)
                            AND (@SearchTerm IS NULL OR (Name LIKE '%' + @SearchTerm + '%' OR Brand LIKE '%' + @SearchTerm + '%'));";

                var sql = $@"
            SELECT Id, SerialNumber, Name, Brand, Category, Description, Price, DiscountPercentage, StockQuantity, ImagePath, IsActive
            FROM dbo.[Products]
            WHERE IsActive = 1
              AND (@Brand IS NULL OR Brand = @Brand)
              AND (@Category IS NULL OR Category = @Category)
              AND (@SearchTerm IS NULL OR (Name LIKE '%' + @SearchTerm + '%' OR Brand LIKE '%' + @SearchTerm + '%'))
            ORDER BY {orderBy}
                OFFSET ((@PageNumber - 1) * @PageSize) ROWS FETCH NEXT @PageSize ROWS ONLY;";

        return await QueryPagedProductsAsync(countSql, sql, pageNumber, pageSize, brand, category, searchTerm);
    }

    // Gets all products for admin with paging and optional filters/search
    public async Task<PagedResult<Product>> GetAllPagedAsync(
        int pageNumber,
        int pageSize,
        string? sortBy,
        string? brand,
        string? category,
        string? searchTerm)
    {
        var orderBy = BuildOrderBy(sortBy, allowNewest: true);

                var countSql = @"
                        SELECT COUNT(*)
                        FROM dbo.[Products]
                        WHERE (@Brand IS NULL OR Brand = @Brand)
                            AND (@Category IS NULL OR Category = @Category)
                            AND (@SearchTerm IS NULL OR (Name LIKE '%' + @SearchTerm + '%' OR Brand LIKE '%' + @SearchTerm + '%'));";

                var sql = $@"
            SELECT Id, SerialNumber, Name, Brand, Category, Description, Price, DiscountPercentage, StockQuantity, ImagePath, IsActive
            FROM dbo.[Products]
            WHERE (@Brand IS NULL OR Brand = @Brand)
              AND (@Category IS NULL OR Category = @Category)
              AND (@SearchTerm IS NULL OR (Name LIKE '%' + @SearchTerm + '%' OR Brand LIKE '%' + @SearchTerm + '%'))
            ORDER BY {orderBy}
                OFFSET ((@PageNumber - 1) * @PageSize) ROWS FETCH NEXT @PageSize ROWS ONLY;";

        return await QueryPagedProductsAsync(countSql, sql, pageNumber, pageSize, brand, category, searchTerm);
    }

    // Builds a ORDER BY clause
    internal static string BuildOrderBy(string? sortBy, bool allowNewest)
    {
        return sortBy?.Trim().ToLowerInvariant() switch
        {
            "name_asc" => "Name ASC",
            "price_asc" => "Price ASC",
            "price_desc" => "Price DESC",
            "discount_desc" => "DiscountPercentage DESC",
            "newest" when allowNewest => "Id DESC",
            _ => "Id DESC"
        };
    }

    // Gets all products for admin
    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        const string sql = @"
            SELECT Id, SerialNumber, Name, Brand, Category, Description, Price, DiscountPercentage, StockQuantity, ImagePath, IsActive
            FROM dbo.[Products]
            ORDER BY Id DESC";

        var products = new List<Product>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            products.Add(MapProduct(reader));
        }

        return products;
    }

    // Gets a product by id
    public async Task<Product?> GetByIdAsync(int productId)
    {
        const string sql = @"
            SELECT Id, SerialNumber, Name, Brand, Category, Description, Price, DiscountPercentage, StockQuantity, ImagePath, IsActive
            FROM dbo.[Products]
            WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return MapProduct(reader);
    }

    // Creates a new product and returns the new id
    public async Task<int> CreateAsync(Product product)
    {
        const string sql = @"
            INSERT INTO dbo.[Products] (SerialNumber, Name, Brand, Category, Description, Price, DiscountPercentage, StockQuantity, ImagePath)
            VALUES (@SerialNumber, @Name, @Brand, @Category, @Description, @Price, @DiscountPercentage, @StockQuantity, @ImagePath);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@SerialNumber", SqlDbType.NVarChar, 100).Value = product.SerialNumber;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = product.Name;
        command.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value = product.Brand;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value = product.Category;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value =
            string.IsNullOrWhiteSpace(product.Description) ? DBNull.Value : product.Description;
        var priceParam = command.Parameters.Add("@Price", SqlDbType.Decimal);
        priceParam.Precision = 18;
        priceParam.Scale = 2;
        priceParam.Value = product.Price;
        command.Parameters.Add("@DiscountPercentage", SqlDbType.Int).Value = product.DiscountPercentage;
        command.Parameters.Add("@StockQuantity", SqlDbType.Int).Value = product.StockQuantity;
        command.Parameters.Add("@ImagePath", SqlDbType.NVarChar, 500).Value = product.ImagePath;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return result is null ? 0 : Convert.ToInt32(result);
    }

    // Updates an existing product
    public async Task<bool> UpdateAsync(Product product)
    {
        const string sql = @"
            UPDATE dbo.[Products]
            SET SerialNumber = @SerialNumber,
                Name = @Name,
                Brand = @Brand,
                Category = @Category,
                Description = @Description,
                Price = @Price,
                DiscountPercentage = @DiscountPercentage,
                StockQuantity = @StockQuantity,
                ImagePath = @ImagePath
            WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@SerialNumber", SqlDbType.NVarChar, 100).Value = product.SerialNumber;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = product.Name;
        command.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value = product.Brand;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value = product.Category;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value =
            string.IsNullOrWhiteSpace(product.Description) ? DBNull.Value : product.Description;
        var priceParam = command.Parameters.Add("@Price", SqlDbType.Decimal);
        priceParam.Precision = 18;
        priceParam.Scale = 2;
        priceParam.Value = product.Price;
        command.Parameters.Add("@DiscountPercentage", SqlDbType.Int).Value = product.DiscountPercentage;
        command.Parameters.Add("@StockQuantity", SqlDbType.Int).Value = product.StockQuantity;
        command.Parameters.Add("@ImagePath", SqlDbType.NVarChar, 500).Value = product.ImagePath;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = product.Id;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    // Soft deletes a product by id
    public async Task<bool> SoftDeleteAsync(int productId)
    {
        const string sql = @"
            UPDATE dbo.[Products]
            SET IsActive = 0
            WHERE Id = @Id
              AND IsActive = 1";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    // Toggles IsActive for a product
    public async Task<bool> ToggleStatusAsync(int productId)
    {
        const string sql = @"
            UPDATE dbo.[Products]
            SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END
            WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    private async Task<PagedResult<Product>> QueryPagedProductsAsync(
        string countSql,
        string sql,
        int pageNumber,
        int pageSize,
        string? brand,
        string? category,
        string? searchTerm)
    {
        var products = new List<Product>();
        var normalizedBrand = string.IsNullOrWhiteSpace(brand) ? null : brand.Trim();
        var normalizedCategory = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        var normalizedSearch = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
        var totalCount = 0;

        await using var connection = new SqlConnection(_connectionString);
        await using var countCommand = new SqlCommand(countSql, connection);
        await using var command = new SqlCommand(sql, connection);

        countCommand.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value =
            normalizedBrand is null ? DBNull.Value : normalizedBrand;
        countCommand.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value =
            normalizedCategory is null ? DBNull.Value : normalizedCategory;
        countCommand.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 200).Value =
            normalizedSearch is null ? DBNull.Value : normalizedSearch;

        command.Parameters.Add("@PageNumber", SqlDbType.Int).Value = pageNumber;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
        command.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value =
            normalizedBrand is null ? DBNull.Value : normalizedBrand;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value =
            normalizedCategory is null ? DBNull.Value : normalizedCategory;
        command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 200).Value =
            normalizedSearch is null ? DBNull.Value : normalizedSearch;

        await connection.OpenAsync();
        totalCount = (int?)(await countCommand.ExecuteScalarAsync()) ?? 0;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            products.Add(MapProduct(reader));
        }

        return new PagedResult<Product>
        {
            Items = products,
            TotalCount = totalCount
        };
    }

    // Maps the current row into a product instance
    private static Product MapProduct(SqlDataReader reader)
    {
        return new Product
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            SerialNumber = reader.GetString(reader.GetOrdinal("SerialNumber")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Brand = reader.GetString(reader.GetOrdinal("Brand")),
            Category = reader.GetString(reader.GetOrdinal("Category")),
            Description = reader.GetString(reader.GetOrdinal("Description")),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            DiscountPercentage = reader.GetInt32(reader.GetOrdinal("DiscountPercentage")),
            StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity")),
            ImagePath = reader.GetString(reader.GetOrdinal("ImagePath")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
        };
    }
}
