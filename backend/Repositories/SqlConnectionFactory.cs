using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using ECommerceWebsite.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ECommerceWebsite.Repositories;

// Creates SQL Server connections for repositories using configured connection strings
public sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IOptions<ConnectionStringsOptions> options)
    {
        _connectionString = options.Value.DefaultConnection;
    }

    // Opens a new connection
    public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    // Begins a transaction on the provided connection
    public Task<DbTransaction> BeginTransactionAsync(DbConnection connection, CancellationToken cancellationToken = default)
    {
        return connection.BeginTransactionAsync(cancellationToken).AsTask();
    }
}
