using System.Data;
using Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infrastructure.EntityFrameworkCore;

public sealed class EfUnitOfWork<TContext>(TContext db) : IUnitOfWork where TContext : DbContext
{
    private bool _inTransaction;

    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        IsolationLevel isolation = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default
    )
    {
        return ExecuteInTransactionAsync<object?>(async ct =>
        {
            await action(ct);
            return null;
        }, isolation, cancellationToken);
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        IsolationLevel isolation = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default
    )
    {
        if (_inTransaction)
            return await action(cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(isolation, cancellationToken);
        _inTransaction = true;
        try
        {
            var result = await action(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            _inTransaction = false;
        }
    }

    public async Task<TResult> ExecuteWithCodeRetryAsync<TEntity, TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default) where TEntity : class
    {
        if (_inTransaction || db.ChangeTracker.HasChanges())
            throw new InvalidOperationException("Code allocation must start its own unit of work without pending changes.");

        var entityType = db.Model.FindEntityType(typeof(TEntity))!;
        var codeIndex = entityType.GetIndexes().Single(index =>
            index.IsUnique && index.Properties.Count == 1 && index.Properties[0].Name == "Code");
        var constraintName = codeIndex.GetDatabaseName();

        const int maxAttempts = 5;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await ExecuteInTransactionAsync(action, cancellationToken: cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                   { SqlState: PostgresErrorCodes.UniqueViolation } pg && pg.ConstraintName == constraintName)
            {
                // The transaction has rolled back. Discard staged entities and audit logs before replaying it.
                db.ChangeTracker.Clear();
                if (attempt == maxAttempts)
                    throw;
            }
        }
    }
}
