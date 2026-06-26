using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace ECommerceWebsite.Tests.Integration;

public sealed class SecurityIntegrationTests : IClassFixture<SecurityIntegrationTests.CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SecurityIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task IDOR_Orders_ReturnsForbiddenOrNotFound()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            JwtTokenHelper.CreateToken(userId: 4, role: "Customer"));

        var response = await client.GetAsync("/api/orders/9999");

        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task AdminRouteAccess_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            JwtTokenHelper.CreateToken(userId: 2, role: "Customer"));

        using var content = new MultipartFormDataContent();
        var response = await client.PostAsync("/api/products", content);

        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    [Fact]
    public async Task RoleInjectionAtRegister_IgnoresInjectedRole()
    {
        var client = _factory.CreateClient();
        var payload = new
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.com",
            Password = "StrongPass123",
            PhoneNumber = "1234567890",
            Role = "Admin"
        };

        var response = await client.PostAsync(
            "/api/auth/register",
            new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = _factory.UserStore.GetByEmail("ada@example.com");
        Assert.NotNull(user);
        Assert.Equal("Customer", user!.Role);
    }

    [Fact]
    public async Task TokenValidation_ReturnsUnauthorizedForExpiredAndInvalidTokens()
    {
        var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            JwtTokenHelper.CreateToken(userId: 3, role: "Customer", expiresUtc: DateTime.UtcNow.AddMinutes(-5)));

        var expiredResponse = await client.GetAsync("/api/orders/my-orders");
        Assert.Equal(HttpStatusCode.Unauthorized, expiredResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            JwtTokenHelper.CreateToken(userId: 3, role: "Customer", signingKeyOverride: JwtTokenHelper.InvalidSigningKey));

        var invalidResponse = await client.GetAsync("/api/orders/my-orders");
        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
    }

    [Fact]
    public async Task MissingClaims_ReturnsUnauthorizedOrForbidden()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            JwtTokenHelper.CreateToken(userId: null, role: "Customer"));

        var response = await client.GetAsync("/api/orders/my-orders");

        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        public InMemoryUserRepository UserStore { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(config =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = JwtTokenHelper.Issuer,
                    ["Jwt:Audience"] = JwtTokenHelper.Audience,
                    ["Jwt:SigningKey"] = JwtTokenHelper.SigningKey,
                    ["Jwt:AccessTokenMinutes"] = "60"
                };

                config.AddInMemoryCollection(settings);
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUserRepository>();
                services.AddSingleton<IUserRepository>(UserStore);

                services.RemoveAll<IJwtTokenService>();
                services.AddSingleton<IJwtTokenService, JwtTokenService>();
            });
        }
    }

    public sealed class InMemoryUserRepository : IUserRepository
    {
        private readonly ConcurrentDictionary<int, User> _users = new();
        private int _nextId = 1;

        public User? GetByEmail(string email)
        {
            return _users.Values.FirstOrDefault(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));
        }

        public Task<User?> GetByEmailAsync(string email)
        {
            return Task.FromResult(GetByEmail(email));
        }

        public Task<User?> GetByIdAsync(int userId)
        {
            _users.TryGetValue(userId, out var user);
            return Task.FromResult(user);
        }

        public Task<bool> EmailExistsForAnotherUserAsync(int userId, string email)
        {
            var exists = _users.Values.Any(user => user.Id != userId && string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(exists);
        }

        public Task<int> CreateAsync(string firstName, string lastName, string email, string passwordHash, string phoneNumber = "")
        {
            var id = _nextId++;
            var user = new User
            {
                Id = id,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                PasswordHash = passwordHash,
                PhoneNumber = phoneNumber,
                Role = "Customer"
            };

            _users.TryAdd(id, user);
            return Task.FromResult(id);
        }

        public Task<bool> UpdateProfileAsync(int userId, string firstName, string lastName, string email, string phoneNumber = "")
        {
            if (!_users.TryGetValue(userId, out var existing))
            {
                return Task.FromResult(false);
            }

            _users[userId] = new User
            {
                Id = existing.Id,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                PasswordHash = existing.PasswordHash,
                PhoneNumber = phoneNumber,
                Role = existing.Role
            };

            return Task.FromResult(true);
        }

        public Task<bool> UpdatePasswordAsync(int userId, string passwordHash)
        {
            if (!_users.TryGetValue(userId, out var existing))
            {
                return Task.FromResult(false);
            }

            _users[userId] = new User
            {
                Id = existing.Id,
                FirstName = existing.FirstName,
                LastName = existing.LastName,
                Email = existing.Email,
                PasswordHash = passwordHash,
                PhoneNumber = existing.PhoneNumber,
                Role = existing.Role
            };

            return Task.FromResult(true);
        }
    }

    private static class JwtTokenHelper
    {
        public const string Issuer = "TestIssuer";
        public const string Audience = "TestAudience";
        public const string SigningKey = "TestSigningKey_32_Chars_Minimum_123";
        public const string InvalidSigningKey = "InvalidSigningKey_32_Chars_Minimum_456";

        public static string CreateToken(int? userId, string role, DateTime? expiresUtc = null, string? signingKeyOverride = null)
        {
            var claims = new List<Claim>();

            if (userId.HasValue)
            {
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
            }

            claims.Add(new Claim(ClaimTypes.Role, role));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKeyOverride ?? SigningKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: Issuer,
                audience: Audience,
                claims: claims,
                expires: expiresUtc ?? DateTime.UtcNow.AddMinutes(30),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
