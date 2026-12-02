using System.Data;
using BlazorTutorial.Application.Interfaces;
using Oracle.ManagedDataAccess.Client;

namespace BlazorTutorial.Infrastructure.Persistence;

public sealed class OracleDbConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new OracleConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
