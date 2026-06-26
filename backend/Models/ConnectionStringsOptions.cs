namespace ECommerceWebsite.Models;

// Configuration class for database connection strings
public sealed class ConnectionStringsOptions
{
    // Gets the default database connection string
    public string DefaultConnection { get; init; } = string.Empty;
}
