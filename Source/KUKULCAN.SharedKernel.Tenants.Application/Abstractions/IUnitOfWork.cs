namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Defines transaction and persistence boundaries required by Application.</summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all pending aggregate and audit changes. Infrastructure must enforce aggregate Version
    /// as an optimistic concurrency token and report stale writes as concurrency failures.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a transaction that protects cross-aggregate invariants. Infrastructure must use an isolation
    /// strategy equivalent to Serializable for operations whose correctness depends on catalog-wide checks.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Commits aggregate changes and audit events atomically.</summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Rolls back aggregate changes and audit events atomically.</summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Releases the transaction resources after commit or rollback.</summary>
    Task EndTransactionAsync(CancellationToken cancellationToken = default);
}
