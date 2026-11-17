using Application.Interfaces.Services;
using Dapper;
using Npgsql;

namespace Infrastructure.Services;

public class DapperService(string connectionString) : IDapperService
{
    public async Task<List<T>> QuerySql<T>(string sql, object? sqlParams,
        CancellationToken cancellationToken = default)
    {
        await using var dbConnection = new NpgsqlConnection(connectionString);
        await dbConnection.OpenAsync(cancellationToken);

        var results = await dbConnection.QueryAsync<T>(sql, sqlParams);

        await dbConnection.CloseAsync();

        return results.ToList();
    }

    public async Task ExecuteSql(string sql, object? sqlParams,
        CancellationToken cancellationToken = default)
    {
        await using var dbConnection = new NpgsqlConnection(connectionString);
        await dbConnection.OpenAsync(cancellationToken);

        await dbConnection.ExecuteAsync(sql, sqlParams);

        await dbConnection.CloseAsync();
    }
}