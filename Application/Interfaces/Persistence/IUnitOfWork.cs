using System.Data;

namespace Application.Interfaces.Persistence;

public interface IUnitOfWork
{
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        IsolationLevel isolation = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default
    );

    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        IsolationLevel isolation = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default
    );

    // The action generates a fresh code and stages all related writes on every attempt.
    Task<TResult> ExecuteWithCodeRetryAsync<TEntity, TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default
    ) where TEntity : class;
}
