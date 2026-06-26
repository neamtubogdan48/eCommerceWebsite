using System.Data;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

// Implements ADO.NET data access for user records
public sealed class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Gets a user by email address
    public async Task<User?> GetByEmailAsync(string email)
    {
        const string sql = @"
            SELECT Id, FirstName, LastName, Email, PasswordHash, PhoneNumber, Role
            FROM dbo.[Users]
            WHERE Email = @Email";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = email;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return MapUser(reader);
    }

    // Gets a user by id
    public async Task<User?> GetByIdAsync(int userId)
    {
        const string sql = @"
            SELECT Id, FirstName, LastName, Email, PasswordHash, PhoneNumber, Role
            FROM dbo.[Users]
            WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return MapUser(reader);
    }

    // Checks whether an email is already used by another user
    public async Task<bool> EmailExistsForAnotherUserAsync(int userId, string email)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.[Users]
                WHERE Email = @Email
                  AND Id <> @UserId
            ) THEN 1 ELSE 0 END";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = email;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return result is not null && Convert.ToInt32(result) == 1;
    }

    // Creates a new user and returns the new id
    public async Task<int> CreateAsync(string firstName, string lastName, string email, string passwordHash, string phoneNumber = "")
    {
        const string sql = @"
            INSERT INTO dbo.[Users] (FirstName, LastName, Email, PasswordHash, PhoneNumber)
            VALUES (@FirstName, @LastName, @Email, @PasswordHash, @PhoneNumber);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 100).Value = firstName;
        command.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = lastName;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = email;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 255).Value = passwordHash;
        command.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 20).Value = phoneNumber;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();

        return result is null ? 0 : Convert.ToInt32(result);
    }

    // Updates the user's profile information
    public async Task<bool> UpdateProfileAsync(int userId, string firstName, string lastName, string email, string phoneNumber = "")
    {
        const string sql = @"
            UPDATE dbo.[Users]
            SET FirstName = @FirstName,
                LastName = @LastName,
                Email = @Email,
                PhoneNumber = @PhoneNumber
            WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 100).Value = firstName;
        command.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = lastName;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = email;
        command.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 20).Value = phoneNumber;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }

    // Updates the user's password hash
    public async Task<bool> UpdatePasswordAsync(int userId, string passwordHash)
    {
        const string sql = @"
            UPDATE dbo.[Users]
            SET PasswordHash = @PasswordHash
            WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 255).Value = passwordHash;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        var affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }

    // Maps the current row from the reader into a user instance
    private static User MapUser(SqlDataReader reader)
    {
        return new User
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            FirstName = reader.GetString(reader.GetOrdinal("FirstName")),
            LastName = reader.GetString(reader.GetOrdinal("LastName")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
            PhoneNumber = reader.GetString(reader.GetOrdinal("PhoneNumber")),
            Role = reader.GetString(reader.GetOrdinal("Role"))
        };
    }
}
