namespace ECommerceWebsite.Services;

// Provides password hashing and verification
public interface IPasswordHasherService
{
    // Hashes a plain-text password
    string HashPassword(string password);

    // Verifies a plain-text password against the stored hash
    bool VerifyPassword(string hashedPassword, string providedPassword);
}
