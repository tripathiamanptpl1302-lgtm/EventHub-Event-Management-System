using Microsoft.Data.SqlClient;

namespace EventPlatform.Data.Infrastructure;

public interface IDbConnectionFactory
{
    SqlConnection CreateConnection();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is missing.", nameof(connectionString));

        _connectionString = connectionString;
    }

    public SqlConnection CreateConnection() => new(_connectionString);
}
