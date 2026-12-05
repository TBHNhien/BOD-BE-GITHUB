namespace Application.Interfaces.Services;

public interface IDapperService
{
    public Task<List<T>> QuerySql<T>(string sql, object? sqlParams, CancellationToken cancellationToken = default);

    public Task ExecuteSql(string sql, object? sqlParams, CancellationToken cancellationToken = default);
}