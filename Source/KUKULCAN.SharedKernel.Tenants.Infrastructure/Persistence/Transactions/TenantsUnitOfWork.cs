using System.Data;
using KUKULCAN.SharedKernel.Abstractions.Capabilities;
using KUKULCAN.SharedKernel.Exceptions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;

/// <summary>EF Core unit of work using serializable transactions for catalogue invariants.</summary>
public sealed class TenantsUnitOfWork(TenantsDbContext context) : IUnitOfWork, IAsyncDisposable, IDisposable
{
    private readonly TenantsDbContext _context = context ?? throw new ArgumentNullException(nameof(context));
    private IDbContextTransaction? _transaction;

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (_context.ChangeTracker.Entries<IHasDomainEvents>()
            .Any(entry => entry.Entity.DomainEvents.Count != 0))
        {
            throw new InvalidOperationException(
                "The current Tenants unit of work does not dispatch domain events. Register a transactional event dispatcher before persisting event-producing aggregates.");
        }

        try
        {
            return await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw CreateConcurrencyException(exception);
        }
        catch (DbUpdateException exception) when (DatabaseConstraintViolation.IsUniqueViolation(exception))
        {
            throw new ConcurrencyException(
                new Error("Persistence.UniqueConstraintConflict", "A concurrent operation violated a catalogue uniqueness constraint."),
                exception);
        }
    }

    /// <inheritdoc />
    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
            throw new InvalidOperationException("A transaction is already in progress.");

        _transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("No active transaction to commit.");

        await _transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("No active transaction to roll back.");

        await _transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task EndTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("No active transaction to end.");

        await _transaction.DisposeAsync().ConfigureAwait(false);
        _transaction = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _transaction?.Dispose();
        _transaction = null;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_transaction is null) return;
        await _transaction.DisposeAsync().ConfigureAwait(false);
        _transaction = null;
    }

    private static ConcurrencyException CreateConcurrencyException(DbUpdateConcurrencyException exception)
        => new(new Error("Persistence.ConcurrencyConflict", "The aggregate or audit sequence was modified by another transaction."), exception);
}
