using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading.Tasks;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;
using ECommerceWebsite.Services;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ECommerceWebsite.Tests.Services;

public sealed class OrderServiceTests
{
    // Disabled products should prevent checkout
    [Fact]
    public async Task ProductDisabled_ReturnsFail()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory);
        var request = BuildRequest();
        var cartItems = new[]
        {
            BuildCartItem(productId: 1, quantity: 1, price: 100m, stock: 5, isActive: false)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Product is not available.", result.Error);
    }

    // Insufficient stock should prevent checkout
    [Fact]
    public async Task OutOfStock_ReturnsFail()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory);
        var request = BuildRequest();
        var cartItems = new[]
        {
            BuildCartItem(productId: 1, quantity: 5, price: 100m, stock: 3, isActive: true)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Insufficient stock for product 1", result.Error);
    }

    // Empty cart should prevent checkout
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task NegativeOrZeroQuantity_FailsValidation(int quantity)
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory);
        var request = BuildRequest();
        var cartItems = new[]
        {
            BuildCartItem(productId: 2, quantity: quantity, price: 50m, stock: 10, isActive: true)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal($"Invalid quantity for product 2", result.Error);
        orderRepository.Verify(
            repo => repo.CreateOrderAsync(
                It.IsAny<DbConnection>(),
                It.IsAny<DbTransaction>(),
                It.IsAny<int>(),
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>()),
            Times.Never);
    }

    // Chceckout should decrease stock for each item
    [Fact]
    public async Task SuccessfulStockDecrease_VerifiesRepositoryCall()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory);
        var request = BuildRequest();
        var cartItems = new[]
        {
            BuildCartItem(productId: 7, quantity: 2, price: 50m, stock: 10, isActive: true)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        orderRepository
            .Setup(repo => repo.CreateOrderAsync(
                It.IsAny<DbConnection>(),
                It.IsAny<DbTransaction>(),
                1,
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync(123);

        orderRepository
            .Setup(repo => repo.AddOrderItemsAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 123, It.IsAny<IReadOnlyList<OrderItemInsert>>()))
            .Returns(Task.CompletedTask);

        orderRepository
            .Setup(repo => repo.DecreaseStockAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 7, 2))
            .ReturnsAsync(true);

        orderRepository
            .Setup(repo => repo.ClearCartAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.True(result.Success);
        orderRepository.Verify(
            repo => repo.DecreaseStockAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 7, 2),
            Times.Once);
    }

    // Check wehter total amount is calculated from the database values, not the request payload
    [Fact]
    public async Task TotalAmountIsCalculatedFromDB()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory, new ShippingOptions
        {
            StandardShippingCost = 0m,
            FreeShippingThreshold = 0m
        });
        var request = BuildRequest();
        var cartItems = new[]
        {
            BuildCartItem(productId: 1, quantity: 2, price: 100m, stock: 10, isActive: true)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        orderRepository
            .Setup(repo => repo.CreateOrderAsync(
                It.IsAny<DbConnection>(),
                It.IsAny<DbTransaction>(),
                1,
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync(42);

        orderRepository
            .Setup(repo => repo.AddOrderItemsAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 42, It.IsAny<IReadOnlyList<OrderItemInsert>>()))
            .Returns(Task.CompletedTask);

        orderRepository
            .Setup(repo => repo.DecreaseStockAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1, 2))
            .ReturnsAsync(true);

        orderRepository
            .Setup(repo => repo.ClearCartAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(200m, result.Data!.TotalAmount);
    }

    // Simulate two concurrent checkouts for the same product with only 1 item in stock
    // One should succeed and decrease stock, the other should fail due to insufficient stock
    [Fact]
    public async Task RaceCondition_OneSuccessOneFail()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory);
        var request = BuildRequest();
        var cartItems = new[]
        {
            BuildCartItem(productId: 5, quantity: 1, price: 25m, stock: 1, isActive: true)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        orderRepository
            .Setup(repo => repo.CreateOrderAsync(
                It.IsAny<DbConnection>(),
                It.IsAny<DbTransaction>(),
                1,
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync(77);

        orderRepository
            .Setup(repo => repo.AddOrderItemsAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 77, It.IsAny<IReadOnlyList<OrderItemInsert>>()))
            .Returns(Task.CompletedTask);

        orderRepository
            .SetupSequence(repo => repo.DecreaseStockAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 5, 1))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        orderRepository
            .Setup(repo => repo.ClearCartAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .Returns(Task.CompletedTask);

        // Act
        var results = await Task.WhenAll(
            service.CreateAsync(1, request),
            service.CreateAsync(1, request));

        // Assert
        Assert.Single(results, result => result.Success);
        Assert.Single(results, result => !result.Success);
    }

    // Applying an invalid promo code should not apply any discount
    [Fact]
    public async Task InvalidPromoCode_DoesNotApplyDiscount()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory, new ShippingOptions
        {
            StandardShippingCost = 0m,
            FreeShippingThreshold = 0m
        });
        var request = BuildRequest("OLD");
        var cartItems = new[]
        {
            BuildCartItem(productId: 9, quantity: 1, price: 120m, stock: 10, isActive: true)
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        discountRepository
            .Setup(repo => repo.GetValidByCodeAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), "OLD"))
            .ReturnsAsync((DiscountCode?)null);

        orderRepository
            .Setup(repo => repo.CreateOrderAsync(
                It.IsAny<DbConnection>(),
                It.IsAny<DbTransaction>(),
                1,
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync(301);

        orderRepository
            .Setup(repo => repo.AddOrderItemsAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 301, It.IsAny<IReadOnlyList<OrderItemInsert>>()))
            .Returns(Task.CompletedTask);

        orderRepository
            .Setup(repo => repo.DecreaseStockAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 9, 1))
            .ReturnsAsync(true);

        orderRepository
            .Setup(repo => repo.ClearCartAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(120m, result.Data!.TotalAmount);
    }

    // Applying a non-cumulative promo code should not discount items that are already discounted
    [Fact]
    public async Task PromoCumulationAbuse_DoesNotDiscountAlreadyDiscountedItems()
    {
        // Arrange
        var orderRepository = new Mock<IOrderRepository>();
        var discountRepository = new Mock<IDiscountCodesRepository>();
        var connectionFactory = CreateConnectionFactory();
        var service = CreateService(orderRepository, discountRepository, connectionFactory, new ShippingOptions
        {
            StandardShippingCost = 0m,
            FreeShippingThreshold = 0m
        });
        var request = BuildRequest("TEST");
        var cartItems = new[]
        {
            BuildCartItem(productId: 10, quantity: 1, price: 100m, stock: 10, isActive: true, discountPercentage: 10)
        };
        var promo = new DiscountCode
        {
            Id = 1,
            Code = "TEST",
            DiscountPercentage = 20,
            IsActive = true,
            CanCumulate = false
        };

        orderRepository
            .Setup(repo => repo.GetCartItemsForCheckoutAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .ReturnsAsync(cartItems);

        discountRepository
            .Setup(repo => repo.GetValidByCodeAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), "TEST"))
            .ReturnsAsync(promo);

        orderRepository
            .Setup(repo => repo.CreateOrderAsync(
                It.IsAny<DbConnection>(),
                It.IsAny<DbTransaction>(),
                1,
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync(302);

        orderRepository
            .Setup(repo => repo.AddOrderItemsAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 302, It.IsAny<IReadOnlyList<OrderItemInsert>>()))
            .Returns(Task.CompletedTask);

        orderRepository
            .Setup(repo => repo.DecreaseStockAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 10, 1))
            .ReturnsAsync(true);

        orderRepository
            .Setup(repo => repo.ClearCartAsync(It.IsAny<DbConnection>(), It.IsAny<DbTransaction>(), 1))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(1, request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(90m, result.Data!.TotalAmount);
    }

    // Helper method to create the service with mocked dependencies
    private static OrderService CreateService(
        Mock<IOrderRepository> orderRepository,
        Mock<IDiscountCodesRepository> discountRepository,
        Mock<IDbConnectionFactory> connectionFactory,
        ShippingOptions? shippingOptions = null)
    {
        var shipping = Options.Create(shippingOptions ?? new ShippingOptions
        {
            StandardShippingCost = 0m,
            FreeShippingThreshold = 0m
        });

        return new OrderService(orderRepository.Object, connectionFactory.Object, shipping, discountRepository.Object);
    }

    // Helper method to create a mock connection factory
    private static Mock<IDbConnectionFactory> CreateConnectionFactory()
    {
        var connection = new Mock<DbConnection>();
        var transaction = new Mock<DbTransaction>();
        var factory = new Mock<IDbConnectionFactory>();

        factory
            .Setup(f => f.CreateOpenConnectionAsync(default))
            .ReturnsAsync(connection.Object);

        factory
            .Setup(f => f.BeginTransactionAsync(connection.Object, default))
            .ReturnsAsync(transaction.Object);

        return factory;
    }

    // Helper method to build a checkout request DTO
    private static OrderCreateRequestDto BuildRequest(string? promoCode = null)
    {
        return new OrderCreateRequestDto
        {
            ShippingAddress = "123 Main St",
            CustomerName = "Test User",
            CustomerPhone = "1234567890",
            PaymentMethod = "Card",
            PromoCode = promoCode
        };
    }

    // Helper method to build a cart item for checkout
    private static OrderCartItem BuildCartItem(int productId, int quantity, decimal price, int stock, bool isActive, int discountPercentage = 0)
    {
        return new OrderCartItem
        {
            ProductId = productId,
            Quantity = quantity,
            Price = price,
            DiscountPercentage = discountPercentage,
            StockQuantity = stock,
            IsActive = isActive
        };
    }
}
