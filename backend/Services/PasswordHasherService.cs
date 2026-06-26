using Microsoft.AspNetCore.Identity;

namespace ECommerceWebsite.Services;

// Uses ASP.NET Core Identity hashing primitives for passwords
public sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object HasherContext = new();

    // Hashes a plain-text password
    public string HashPassword(string password)
    {
        return _hasher.HashPassword(HasherContext, password);
    }

    // Verifies a plain-text password against the stored hash
    public bool VerifyPassword(string hashedPassword, string providedPassword)
    {
        var result = _hasher.VerifyHashedPassword(HasherContext, hashedPassword, providedPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
