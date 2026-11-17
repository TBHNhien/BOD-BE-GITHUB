using System.Data;
using Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.EntityFrameworkCore;

public sealed class EfUnitOfWork<TContext>(TContext db) : IUnitOfWork where TContext : DbContext
{
    private int _depth;
    private IDbContextTransaction? _tx;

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
        _depth++;
        var isOwner = _depth == 1;
        if (isOwner)
        {
            _tx = await db.Database.BeginTransactionAsync(isolation, cancellationToken);
        }

        try
        {
            var result = await action(cancellationToken);
            if (!isOwner) return result;

            await db.SaveChangesAsync(cancellationToken);
            await _tx!.CommitAsync(cancellationToken);

            return result;
        }
        catch
        {
            if (!isOwner || _tx == null) throw;

            try
            {
                await _tx.RollbackAsync(cancellationToken);
            }
            finally
            {
                await _tx.DisposeAsync();
            }

            throw;
        }
        finally
        {
            if (isOwner)
            {
                _tx = null;
                _depth = 0;
            }
            else
            {
                _depth--;
            }
        }
    }
}
