using System.Data;
using Dapper;
using EventPlatform.Models.Common;
using Microsoft.Data.SqlClient;

namespace EventPlatform.Data.Infrastructure;

public abstract class RepositoryBase
{
    private const int NotFoundErrorNumber = 50404;

    protected RepositoryBase(IDbConnectionFactory connectionFactory)
    {
        ConnectionFactory = connectionFactory;
    }

    protected IDbConnectionFactory ConnectionFactory { get; }

    protected async Task<List<T>> QueryAsync<T>(string procedure, object? parameters = null)
    {
        await using var connection = ConnectionFactory.CreateConnection();
        var rows = await RunAsync(() =>
            connection.QueryAsync<T>(procedure, parameters, commandType: CommandType.StoredProcedure));
        return rows.ToList();
    }

    protected async Task<T?> QuerySingleOrDefaultAsync<T>(string procedure, object? parameters = null)
    {
        await using var connection = ConnectionFactory.CreateConnection();
        return await RunAsync(() =>
            connection.QueryFirstOrDefaultAsync<T>(procedure, parameters, commandType: CommandType.StoredProcedure));
    }

    protected async Task<T> ExecuteScalarAsync<T>(string procedure, object? parameters = null)
    {
        await using var connection = ConnectionFactory.CreateConnection();
        var result = await RunAsync(() =>
            connection.ExecuteScalarAsync<T>(procedure, parameters, commandType: CommandType.StoredProcedure));
        return result!;
    }

    protected async Task ExecuteAsync(string procedure, object? parameters = null)
    {
        await using var connection = ConnectionFactory.CreateConnection();
        await RunAsync(() =>
            connection.ExecuteAsync(procedure, parameters, commandType: CommandType.StoredProcedure));
    }

    protected async Task<T> QueryMultipleAsync<T>(string procedure, object? parameters, Func<SqlMapper.GridReader, Task<T>> map)
    {
        await using var connection = ConnectionFactory.CreateConnection();
        return await RunAsync(async () =>
        {
            using var grid = await connection.QueryMultipleAsync(procedure, parameters, commandType: CommandType.StoredProcedure);
            return await map(grid);
        });
    }

    protected static async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (ex.Number == NotFoundErrorNumber)
        {
            throw new NotFoundException(ex.Message);
        }
        catch (SqlException ex) when (ex.Number >= 50000 && ex.Number < 60000)
        {
            throw new BusinessException(ex.Message);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new BusinessException("This record already exists.");
        }
    }
}
