using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerceWebsite.Repositories;

// Provides database connections and transactions
public interface IDbConnectionFactory
{
    Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
    Task<DbTransaction> BeginTransactionAsync(DbConnection connection, CancellationToken cancellationToken = default);
}
