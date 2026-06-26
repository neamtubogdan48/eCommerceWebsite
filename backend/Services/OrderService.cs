using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Services;

// Implements order workflows
public sealed class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ShippingOptions _shippingOptions;
    private readonly IDiscountCodesRepository _discountCodesRepository;

    public OrderService(IOrderRepository orderRepository, IDbConnectionFactory connectionFactory, IOptions<ShippingOptions> shippingOptions, IDiscountCodesRepository discountCodesRepository)
    {
        _orderRepository = orderRepository;
        _connectionFactory = connectionFactory;
        _shippingOptions = shippingOptions.Value;
        _discountCodesRepository = discountCodesRepository;
    }

    // Creates an order from the current cart
    public async Task<ServiceResult<OrderResponseDto>> CreateAsync(int userId, OrderCreateRequestDto request)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();

        // Transaction keeps the checkout consistent
        await using var transaction = await _connectionFactory.BeginTransactionAsync(connection);

        try
        {
            // Get cart items
            var cartItems = await _orderRepository.GetCartItemsForCheckoutAsync(
                connection,
                transaction,
                userId);

            if (cartItems.Count == 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult<OrderResponseDto>.Fail("Cart is empty");
            }

            var orderItems = new List<OrderItemInsert>();

            var shippingAddress = NormalizeRequired(request.ShippingAddress);
            var paymentMethod = NormalizeRequired(request.PaymentMethod);
            var customerName = NormalizeRequired(request.CustomerName);
            var customerPhone = NormalizeRequired(request.CustomerPhone);

            if (shippingAddress is null || paymentMethod is null || customerName is null || customerPhone is null)
            {
                await transaction.RollbackAsync();
                return ServiceResult<OrderResponseDto>.Fail("Order information is required");
            }

            // Prepare order items
            foreach (var item in cartItems)
            {
                if (item.Quantity <= 0)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult<OrderResponseDto>.Fail($"Invalid quantity for product {item.ProductId}");
                }

                if (!item.IsActive)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult<OrderResponseDto>.Fail("Product is not available.");
                }

                var finalPrice = CalculateFinalPrice(item);
                orderItems.Add(new OrderItemInsert
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPriceAtPurchase = finalPrice
                });
            }

            // Promo code validation and application
            string? appliedPromoCode = null;
            DiscountCode? promo = null;

            if (!string.IsNullOrWhiteSpace(request.PromoCode))
            {
                promo = await _discountCodesRepository.GetValidByCodeAsync(connection, transaction, request.PromoCode.Trim());
                if (promo is not null)
                {
                    appliedPromoCode = promo.Code;
                }
            }
            OrderPricingResult pricing;
            try
            {                pricing = CalculateOrderPricing(cartItems, promo, _shippingOptions);
            }
            catch (InvalidOperationException ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult<OrderResponseDto>.Fail(ex.Message);
            }

            var shippingCost = pricing.ShippingCost;
            var finalTotal = pricing.FinalTotal;

            // Create order
            var orderDate = DateTime.UtcNow;
            var orderId = await _orderRepository.CreateOrderAsync(
                connection,
                transaction,
                userId,
                finalTotal,
                shippingCost,
                appliedPromoCode,
                shippingAddress,
                paymentMethod,
                customerName,
                customerPhone,
                orderDate);

            if (orderId <= 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult<OrderResponseDto>.Fail("Order creation failed");
            }

            // Insert order items
            await _orderRepository.AddOrderItemsAsync(
                connection,
                transaction,
                orderId,
                orderItems);

            // Decrease stock for each item
            foreach (var item in orderItems)
            {
                var updated = await _orderRepository.DecreaseStockAsync(
                    connection,
                    transaction,
                    item.ProductId,
                    item.Quantity);

                if (!updated)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult<OrderResponseDto>.Fail(
                        $"Insufficient stock for product {item.ProductId}");
                }
            }

            // Clear cart
            await _orderRepository.ClearCartAsync(connection, transaction, userId);

            await transaction.CommitAsync();

            return ServiceResult<OrderResponseDto>.Ok(new OrderResponseDto
            {
                Id = orderId,
                OrderDate = orderDate,
                TotalAmount = finalTotal,
                ShippingCost = shippingCost,
                PromoCodeApplied = appliedPromoCode,
                ShippingAddress = shippingAddress
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    internal static decimal CalculateFinalPrice(OrderCartItem item)
    {
        return item.Price - (item.Price * item.DiscountPercentage / 100m);
    }

    internal static OrderPricingResult CalculateOrderPricing(
        IReadOnlyList<OrderCartItem> cartItems,
        DiscountCode? promo,
        ShippingOptions shippingOptions)
    {
        var subtotalBeforePromo = 0m;

        foreach (var item in cartItems)
        {
            if (item.Quantity > item.StockQuantity)
            {
                throw new InvalidOperationException($"Insufficient stock for product {item.ProductId}");
            }

            var finalPrice = CalculateFinalPrice(item);
            subtotalBeforePromo += finalPrice * item.Quantity;
        }

        var promoReductionAmount = 0m;
        if (promo is not null)
        {
            if (promo.CanCumulate)
            {
                // Cumulating codes apply to the full subtotal
                promoReductionAmount = subtotalBeforePromo * promo.DiscountPercentage / 100m;
            }
            else
            {
                var subtotalEligible = 0m;
                foreach (var item in cartItems)
                {
                    if (item.DiscountPercentage == 0)
                    {
                        // Non-cumulating codes skip already discounted items
                        var itemFinal = CalculateFinalPrice(item);
                        subtotalEligible += itemFinal * item.Quantity;
                    }
                }

                promoReductionAmount = subtotalEligible * promo.DiscountPercentage / 100m;
            }
        }

        var subtotalAfterPromo = subtotalBeforePromo - promoReductionAmount;
        // Free shipping only after threshold is met post-discount
        var shippingCost = subtotalAfterPromo < shippingOptions.FreeShippingThreshold
            ? shippingOptions.StandardShippingCost
            : 0m;
        var finalTotal = subtotalAfterPromo + shippingCost;

        return new OrderPricingResult(
            subtotalBeforePromo,
            promoReductionAmount,
            subtotalAfterPromo,
            shippingCost,
            finalTotal);
    }

    // Gets all orders for a user
    public async Task<ServiceResult<PagedResult<OrderHistoryOrderDto>>> GetMyOrdersAsync(
        int userId,
        int pageNumber,
        int pageSize)
    {
        var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
        var normalizedPageSize = pageSize < 1 ? 10 : pageSize;
        if (normalizedPageSize > 100)
        {
            normalizedPageSize = 100;
        }

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();

        var result = await _orderRepository.GetOrdersByUserIdAsync(
            connection,
            userId,
            normalizedPageNumber,
            normalizedPageSize);

        var items = result.Items
            .Select(MapToHistoryOrder)
            .ToList();

        return ServiceResult<PagedResult<OrderHistoryOrderDto>>.Ok(new PagedResult<OrderHistoryOrderDto>
        {
            Items = items,
            TotalCount = result.TotalCount
        });
    }

    // Gets all orders across the platform for admin
    public async Task<ServiceResult<PagedResult<OrderAdminDto>>> GetAllOrdersAdminAsync(
        int pageNumber,
        int pageSize,
        string? sortBy = null,
        string? sortOrder = null)
    {
        var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
        var normalizedPageSize = pageSize < 1 ? 10 : pageSize;
        if (normalizedPageSize > 100)
        {
            normalizedPageSize = 100;
        }

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();

        var result = await _orderRepository.GetAllOrdersAdminAsync(
            connection,
            normalizedPageNumber,
            normalizedPageSize,
            sortBy,
            sortOrder);

        var items = result.Items
            .Select(o => new OrderAdminDto
            {
                Id = o.Id,
                UserId = o.UserId,
                UserEmail = o.UserEmail,
                OrderDate = o.OrderDate,
                TotalAmount = o.TotalAmount,
                ShippingCost = o.ShippingCost,
                PaymentMethod = o.PaymentMethod,
                CustomerName = o.CustomerName,
                CustomerPhone = o.CustomerPhone,
                PromoCodeApplied = o.PromoCodeApplied
            })
            .ToList();

        return ServiceResult<PagedResult<OrderAdminDto>>.Ok(new PagedResult<OrderAdminDto>
        {
            Items = items,
            TotalCount = result.TotalCount
        });
    }

    // Gets a single order by id
    public async Task<ServiceResult<OrderHistoryOrderDto?>> GetOrderByIdAsync(int orderId)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();

        var order = await _orderRepository.GetOrderByIdAsync(connection, orderId);
        if (order == null)
        {
            return ServiceResult<OrderHistoryOrderDto?>.Ok(null);
        }

        var dto = MapToHistoryOrder(order);
        return ServiceResult<OrderHistoryOrderDto?>.Ok(dto);
    }

    // Maps a history order to DTO
    private static OrderHistoryOrderDto MapToHistoryOrder(OrderHistoryOrder order)
    {
        var items = order.Items
            .Select(item => new OrderHistoryItemDto
            {
                ProductId = item.ProductId,
                Brand = item.Brand,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPriceAtPurchase = item.UnitPriceAtPurchase,
                ImagePath = item.ImagePath
            })
            .ToList();

        return new OrderHistoryOrderDto
        {
            Id = order.Id,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            ShippingCost = order.ShippingCost,
            ShippingAddress = order.ShippingAddress,
            CustomerName = order.CustomerName,
            CustomerPhone = order.CustomerPhone,
            PaymentMethod = order.PaymentMethod,
            PromoCodeApplied = order.PromoCodeApplied,
            Items = items
        };
    }

    // Normalizes required string fields by trimming and converting empty to null
    private static string? NormalizeRequired(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}

internal sealed record OrderPricingResult(
    decimal SubtotalBeforePromo,
    decimal PromoReductionAmount,
    decimal SubtotalAfterPromo,
    decimal ShippingCost,
    decimal FinalTotal);
