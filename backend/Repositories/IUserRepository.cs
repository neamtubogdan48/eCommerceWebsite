using ECommerceWebsite.Models;

namespace ECommerceWebsite.Repositories;

// Provides data access for user records
public interface IUserRepository
{
    // Gets a user by email address
    Task<User?> GetByEmailAsync(string email);

    // Gets a user by id
    Task<User?> GetByIdAsync(int userId);

    // Checks whether an email is used by another user
    Task<bool> EmailExistsForAnotherUserAsync(int userId, string email);

    // Creates a new user and returns the new id
    Task<int> CreateAsync(string firstName, string lastName, string email, string passwordHash, string phoneNumber = "");

    // Updates the user's profile information
    Task<bool> UpdateProfileAsync(int userId, string firstName, string lastName, string email, string phoneNumber = "");

    // Updates the user's password hash
    Task<bool> UpdatePasswordAsync(int userId, string passwordHash);
}
