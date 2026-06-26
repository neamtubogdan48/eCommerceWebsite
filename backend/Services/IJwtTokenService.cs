namespace ECommerceWebsite.Services;

// Provides JWT access token generation
public interface IJwtTokenService
{
    // Generates a signed JWT for the specified user
    string GenerateToken(int userId, string email, string role);
}
