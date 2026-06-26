namespace ECommerceWebsite.Models;

// Represents JWT settings from configuration
public sealed class JwtOptions
{
    // Gets the JWT issuer
    public string Issuer { get; init; } = string.Empty;

    // Gets the JWT audience
    public string Audience { get; init; } = string.Empty;

    // Gets the signing key used for token generation
    public string SigningKey { get; init; } = string.Empty;

    // Gets the access token lifetime in minutes
    public int AccessTokenMinutes { get; init; } = 60;
}
