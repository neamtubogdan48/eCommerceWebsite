using System.Data;
using System.Data.Common;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;

namespace ECommerceWebsite.Repositories;

// Implements ADO.NET data access for orders
public sealed class OrderRepository : IOrderRepository
{
    // Gets cart items with product pricing and stock for checkout
    public async Task<IReadOnlyList<OrderCartItem>> GetCartItemsForCheckoutAsync(
        DbConnection connection,
        DbTransaction transaction,
        int userId)
    {
        var sqlConnection = (SqlConnection)connection;
        var sqlTransaction = (SqlTransaction)transaction;
        const string sql = @"
            SELECT c.ProductId, c.Quantity, p.Price, p.DiscountPercentage, p.StockQuantity, p.IsActive
            FROM dbo.[CartItems] c
            INNER JOIN dbo.[Products] p ON p.Id = c.ProductId
            WHERE c.UserId = @UserId";

        var items = new List<OrderCartItem>();

        await using var command = new SqlCommand(sql, sqlConnection, sqlTransaction);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new OrderCartItem
            {
                ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
                Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                DiscountPercentage = reader.GetInt32(reader.GetOrdinal("DiscountPercentage")),
                StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            });
        }

        return items;
    }

    // Creates an order and returns the new id
    public async Task<int> CreateOrderAsync(
        DbConnection connection,
        DbTransaction transaction,
        int userId,
        decimal totalAmount,
        decimal shippingCost,
        string? promoCodeApplied,
        string shippingAddress,
        string paymentMethod,
        string customerName,
        string customerPhone,
        DateTime orderDate)
    {
        const string sql = @"
            INSERT INTO dbo.[Orders] (UserId, OrderDate, TotalAmount, ShippingCost, PromoCodeApplied, ShippingAddress, PaymentMethod, CustomerName, CustomerPhone)
            VALUES (@UserId, @OrderDate, @TotalAmount, @ShippingCost, @PromoCodeApplied, @ShippingAddress, @PaymentMethod, @CustomerName, @CustomerPhone);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        var sqlConnection = (SqlConnection)connection;
        var sqlTransaction = (SqlTransaction)transaction;
        await using var command = new SqlCommand(sql, sqlConnection, sqlTransaction);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@OrderDate", SqlDbType.DateTime).Value = orderDate;
        var totalParam = command.Parameters.Add("@TotalAmount", SqlDbType.Decimal);
        totalParam.Precision = 18;
        totalParam.Scale = 2;
        totalParam.Value = totalAmount;

        var shippingParam = command.Parameters.Add("@ShippingCost", SqlDbType.Decimal);
        shippingParam.Precision = 18;
        shippingParam.Scale = 2;
        shippingParam.Value = shippingCost;

        var promoParam = command.Parameters.Add("@PromoCodeApplied", SqlDbType.NVarChar, 50);
        promoParam.Value = string.IsNullOrWhiteSpace(promoCodeApplied) ? (object)DBNull.Value : promoCodeApplied;
        command.Parameters.Add("@ShippingAddress", SqlDbType.NVarChar, 500).Value = shippingAddress;
        command.Parameters.Add("@PaymentMethod", SqlDbType.NVarChar, 50).Value = paymentMethod;
        command.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 200).Value = customerName;
        command.Parameters.Add("@CustomerPhone", SqlDbType.NVarChar, 20).Value = customerPhone;

        var result = await command.ExecuteScalarAsync();
        return result is null ? 0 : Convert.ToInt32(result);
    }

    // Inserts order items
    public async Task AddOrderItemsAsync(
        DbConnection connection,
        DbTransaction transaction,
        int orderId,
        IReadOnlyList<OrderItemInsert> items)
    {
        var sqlConnection = (SqlConnection)connection;
        var sqlTransaction = (SqlTransaction)transaction;
        const string sql = @"
            INSERT INTO dbo.[OrderItems] (OrderId, ProductId, Quantity, UnitPriceAtPurchase)
            VALUES (@OrderId, @ProductId, @Quantity, @UnitPriceAtPurchase);";

        await using var command = new SqlCommand(sql, sqlConnection, sqlTransaction);
        command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
        var productIdParam = command.Parameters.Add("@ProductId", SqlDbType.Int);
        var quantityParam = command.Parameters.Add("@Quantity", SqlDbType.Int);
        var priceParam = command.Parameters.Add("@UnitPriceAtPurchase", SqlDbType.Decimal);
        priceParam.Precision = 18;
        priceParam.Scale = 2;

        foreach (var item in items)
        {
            productIdParam.Value = item.ProductId;
            quantityParam.Value = item.Quantity;
            priceParam.Value = item.UnitPriceAtPurchase;
            await command.ExecuteNonQueryAsync();
        }
    }

    // Decreases product stock for an order item
    public async Task<bool> DecreaseStockAsync(
        DbConnection connection,
        DbTransaction transaction,
        int productId,
        int quantity)
    {
        var sqlConnection = (SqlConnection)connection;
        var sqlTransaction = (SqlTransaction)transaction;
        const string sql = @"
            UPDATE dbo.[Products]
            SET StockQuantity = StockQuantity - @Quantity
            WHERE Id = @Id
              AND StockQuantity >= @Quantity";

        await using var command = new SqlCommand(sql, sqlConnection, sqlTransaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;
        command.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;

        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    // Clears the cart for a user
    public async Task ClearCartAsync(
        DbConnection connection,
        DbTransaction transaction,
        int userId)
    {
        var sqlConnection = (SqlConnection)connection;
        var sqlTransaction = (SqlTransaction)transaction;
        const string sql = @"
            DELETE FROM dbo.[CartItems]
            WHERE UserId = @UserId";

        await using var command = new SqlCommand(sql, sqlConnection, sqlTransaction);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        await command.ExecuteNonQueryAsync();
    }

    // Gets all orders and items for a user
    public async Task<PagedResult<OrderHistoryOrder>> GetOrdersByUserIdAsync(
        DbConnection connection,
        int userId,
        int pageNumber,
        int pageSize)
    {
        var sqlConnection = (SqlConnection)connection;
        const string countSql = @"
            SELECT COUNT(*)
            FROM dbo.[Orders] o
            WHERE o.UserId = @UserId;";

        await using var countCommand = new SqlCommand(countSql, sqlConnection);
        countCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        var totalCount = (int?)(await countCommand.ExecuteScalarAsync()) ?? 0;

        const string sql = @"
            WITH PagedOrders AS (
                SELECT o.Id
                FROM dbo.[Orders] o
                WHERE o.UserId = @UserId
                ORDER BY o.OrderDate DESC, o.Id DESC
                OFFSET ((@PageNumber - 1) * @PageSize) ROWS
                FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT o.Id AS OrderId,
                   o.OrderDate,
                   o.TotalAmount,
                   o.ShippingCost,
                   o.PromoCodeApplied,
                   o.ShippingAddress,
                   o.CustomerName,
                   o.CustomerPhone,
                   o.PaymentMethod,
                   oi.ProductId,
                   oi.Quantity,
                   oi.UnitPriceAtPurchase,
                   p.Brand,
                   p.Name AS ProductName,
                   p.ImagePath
            FROM PagedOrders po
            INNER JOIN dbo.[Orders] o ON o.Id = po.Id
            LEFT JOIN dbo.[OrderItems] oi ON oi.OrderId = o.Id
            LEFT JOIN dbo.[Products] p ON p.Id = oi.ProductId
            ORDER BY o.OrderDate DESC, o.Id DESC, oi.Id ASC;";

        var orders = new List<OrderHistoryOrder>();
        var ordersById = new Dictionary<int, OrderHistoryOrder>();

        await using var command = new SqlCommand(sql, sqlConnection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@PageNumber", SqlDbType.Int).Value = pageNumber;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

        await using var reader = await command.ExecuteReaderAsync();

        var orderIdOrdinal = reader.GetOrdinal("OrderId");
        var orderDateOrdinal = reader.GetOrdinal("OrderDate");
        var totalAmountOrdinal = reader.GetOrdinal("TotalAmount");
        var shippingCostOrdinal = reader.GetOrdinal("ShippingCost");
        var promoCodeAppliedOrdinal = reader.GetOrdinal("PromoCodeApplied");
        var shippingAddressOrdinal = reader.GetOrdinal("ShippingAddress");
        var customerNameOrdinal = reader.GetOrdinal("CustomerName");
        var customerPhoneOrdinal = reader.GetOrdinal("CustomerPhone");
        var paymentMethodOrdinal = reader.GetOrdinal("PaymentMethod");
        var productIdOrdinal = reader.GetOrdinal("ProductId");
        var quantityOrdinal = reader.GetOrdinal("Quantity");
        var unitPriceOrdinal = reader.GetOrdinal("UnitPriceAtPurchase");
        var brandOrdinal = reader.GetOrdinal("Brand");
        var productNameOrdinal = reader.GetOrdinal("ProductName");
        var imagePathOrdinal = reader.GetOrdinal("ImagePath");

        while (await reader.ReadAsync())
        {
            var orderId = reader.GetInt32(orderIdOrdinal);
            if (!ordersById.TryGetValue(orderId, out var order))
            {
                order = new OrderHistoryOrder
                {
                    Id = orderId,
                    OrderDate = reader.GetDateTime(orderDateOrdinal),
                    TotalAmount = reader.GetDecimal(totalAmountOrdinal),
                    ShippingCost = reader.GetDecimal(shippingCostOrdinal),
                    PromoCodeApplied = await reader.IsDBNullAsync(promoCodeAppliedOrdinal)
                        ? null
                        : reader.GetString(promoCodeAppliedOrdinal),
                    ShippingAddress = reader.GetString(shippingAddressOrdinal),
                    CustomerName = reader.GetString(customerNameOrdinal),
                    CustomerPhone = reader.GetString(customerPhoneOrdinal),
                    PaymentMethod = reader.GetString(paymentMethodOrdinal)
                };

                ordersById.Add(orderId, order);
                orders.Add(order);
            }

            if (reader.IsDBNull(productIdOrdinal))
            {
                continue;
            }

            var item = new OrderHistoryItem
            {
                ProductId = reader.GetInt32(productIdOrdinal),
                Brand = reader.GetString(brandOrdinal),
                ProductName =  reader.GetString(productNameOrdinal),
                Quantity = reader.GetInt32(quantityOrdinal),
                UnitPriceAtPurchase = reader.GetDecimal(unitPriceOrdinal),
                ImagePath = reader.IsDBNull(imagePathOrdinal)
                    ? string.Empty
                    : reader.GetString(imagePathOrdinal)
            };

            order.Items.Add(item);
        }

        return new PagedResult<OrderHistoryOrder>
        {
            Items = orders,
            TotalCount = totalCount
        };
    }

        // Gets a single order and its items by id
    public async Task<OrderHistoryOrder?> GetOrderByIdAsync(
        DbConnection connection,
        int orderId)
    {
        var sqlConnection = (SqlConnection)connection;
            const string sql = @"
                SELECT o.Id AS OrderId,
                       o.OrderDate,
                       o.TotalAmount,
                       o.ShippingCost,
                      o.PromoCodeApplied,
                       o.ShippingAddress,
                       o.CustomerName,
                       o.CustomerPhone,
                       o.PaymentMethod,
                       oi.ProductId,
                       oi.Quantity,
                       oi.UnitPriceAtPurchase,
                       p.Brand,
                       p.Name AS ProductName,
                       p.ImagePath
                FROM dbo.[Orders] o
                LEFT JOIN dbo.[OrderItems] oi ON oi.OrderId = o.Id
                LEFT JOIN dbo.[Products] p ON p.Id = oi.ProductId
                WHERE o.Id = @OrderId
                ORDER BY oi.Id ASC;";

        await using var command = new SqlCommand(sql, sqlConnection);
        command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

        await using var reader = await command.ExecuteReaderAsync();

        OrderHistoryOrder? order = null;

        var orderIdOrdinal = reader.GetOrdinal("OrderId");
        var orderDateOrdinal = reader.GetOrdinal("OrderDate");
        var totalAmountOrdinal = reader.GetOrdinal("TotalAmount");
        var shippingCostOrdinal = reader.GetOrdinal("ShippingCost");
        var promoCodeAppliedOrdinal = reader.GetOrdinal("PromoCodeApplied");
        var shippingAddressOrdinal = reader.GetOrdinal("ShippingAddress");
        var customerNameOrdinal = reader.GetOrdinal("CustomerName");
        var customerPhoneOrdinal = reader.GetOrdinal("CustomerPhone");
        var paymentMethodOrdinal = reader.GetOrdinal("PaymentMethod");
        var productIdOrdinal = reader.GetOrdinal("ProductId");
        var quantityOrdinal = reader.GetOrdinal("Quantity");
        var unitPriceOrdinal = reader.GetOrdinal("UnitPriceAtPurchase");
        var brandOrdinal = reader.GetOrdinal("Brand");
        var productNameOrdinal = reader.GetOrdinal("ProductName");
        var imagePathOrdinal = reader.GetOrdinal("ImagePath");

        while (await reader.ReadAsync())
        {
            if (order == null)
            {
                order = new OrderHistoryOrder
                {
                    Id = reader.GetInt32(orderIdOrdinal),
                    OrderDate = reader.GetDateTime(orderDateOrdinal),
                    TotalAmount = reader.GetDecimal(totalAmountOrdinal),
                    ShippingCost = reader.GetDecimal(shippingCostOrdinal),
                    PromoCodeApplied = await reader.IsDBNullAsync(promoCodeAppliedOrdinal)
                        ? null
                        : reader.GetString(promoCodeAppliedOrdinal),
                    ShippingAddress = reader.GetString(shippingAddressOrdinal),
                    CustomerName = reader.GetString(customerNameOrdinal),
                    CustomerPhone = reader.GetString(customerPhoneOrdinal),
                    PaymentMethod = reader.GetString(paymentMethodOrdinal)
                };
            }

            if (await reader.IsDBNullAsync(productIdOrdinal))
            {
                continue;
            }

            var item = new OrderHistoryItem
            {
                ProductId = reader.GetInt32(productIdOrdinal),
                Brand = reader.GetString(brandOrdinal),
                ProductName = reader.GetString(productNameOrdinal),
                Quantity = reader.GetInt32(quantityOrdinal),
                UnitPriceAtPurchase = reader.GetDecimal(unitPriceOrdinal),
                ImagePath = await reader.IsDBNullAsync(imagePathOrdinal)
                    ? string.Empty
                    : reader.GetString(imagePathOrdinal)
            };

            order.Items.Add(item);
        }

        return order;
    }

        // Gets all orders across the platform for admin view
        public async Task<PagedResult<OrderAdmin>> GetAllOrdersAdminAsync(
            DbConnection connection,
            int pageNumber,
            int pageSize,
            string? sortBy = null,
            string? sortOrder = null)
        {
            var sqlConnection = (SqlConnection)connection;
            const string countSql = @"SELECT COUNT(*) FROM dbo.[Orders];";
            await using var countCommand = new SqlCommand(countSql, sqlConnection);
            var totalCount = (int?)(await countCommand.ExecuteScalarAsync()) ?? 0;

            // Build ORDER BY clause based on sortBy and sortOrder
            string orderByClause = "o.OrderDate DESC, o.Id DESC";
            if (!string.IsNullOrEmpty(sortBy))
            {
                var direction = sortOrder?.ToUpperInvariant() == "ASC" ? "ASC" : "DESC";
                orderByClause = sortBy switch
                {
                    "date" => $"o.OrderDate {direction}, o.Id {direction}",
                    "value" => $"o.TotalAmount {direction}, o.OrderDate DESC",
                    _ => "o.OrderDate DESC, o.Id DESC"
                };
            }

            var sql = $@"
                SELECT o.Id AS OrderId,
                       o.UserId,
                       u.Email AS UserEmail,
                       o.CustomerName,
                       o.CustomerPhone,
                       o.OrderDate,
                       o.TotalAmount,
                       o.ShippingCost,
                       o.PromoCodeApplied,
                       o.PaymentMethod
                FROM dbo.[Orders] o
                INNER JOIN dbo.[Users] u ON u.Id = o.UserId
                ORDER BY {orderByClause}
                OFFSET ((@PageNumber - 1) * @PageSize) ROWS
                FETCH NEXT @PageSize ROWS ONLY;";

            var results = new List<OrderAdmin>();

            await using var command = new SqlCommand(sql, sqlConnection);
            command.Parameters.Add("@PageNumber", SqlDbType.Int).Value = pageNumber;
            command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            await using var reader = await command.ExecuteReaderAsync();

            var idOrdinal = reader.GetOrdinal("OrderId");
            var userIdOrdinal = reader.GetOrdinal("UserId");
            var userEmailOrdinal = reader.GetOrdinal("UserEmail");
            var orderDateOrdinal = reader.GetOrdinal("OrderDate");
            var totalAmountOrdinal = reader.GetOrdinal("TotalAmount");
            var shippingCostOrdinal = reader.GetOrdinal("ShippingCost");
            var promoCodeAppliedOrdinal = reader.GetOrdinal("PromoCodeApplied");
            var paymentMethodOrdinal = reader.GetOrdinal("PaymentMethod");
            var customerNameOrdinal = reader.GetOrdinal("CustomerName");
            var customerPhoneOrdinal = reader.GetOrdinal("CustomerPhone");

            while (await reader.ReadAsync())
            {
                results.Add(new OrderAdmin
                {
                    Id = reader.GetInt32(idOrdinal),
                    UserId = reader.GetInt32(userIdOrdinal),
                    UserEmail = reader.GetString(userEmailOrdinal),
                    OrderDate = reader.GetDateTime(orderDateOrdinal),
                    TotalAmount = reader.GetDecimal(totalAmountOrdinal),
                    ShippingCost = reader.GetDecimal(shippingCostOrdinal),
                    PromoCodeApplied = await reader.IsDBNullAsync(promoCodeAppliedOrdinal)
                        ? null
                        : reader.GetString(promoCodeAppliedOrdinal),
                    PaymentMethod = reader.GetString(paymentMethodOrdinal),
                    CustomerName = reader.GetString(customerNameOrdinal),
                    CustomerPhone = reader.GetString(customerPhoneOrdinal)
                });
            }

            return new PagedResult<OrderAdmin>
            {
                Items = results,
                TotalCount = totalCount
            };
        }
}
