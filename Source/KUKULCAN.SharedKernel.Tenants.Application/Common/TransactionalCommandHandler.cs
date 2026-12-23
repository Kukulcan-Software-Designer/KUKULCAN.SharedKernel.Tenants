using KUKULCAN.SharedKernel.Exceptions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

namespace KUKULCAN.SharedKernel.Tenants.Application.Common;

/// <summary>Executes aggregate changes and audit writes atomically.</summary>
internal static class TransactionalCommandHandler
{
    /// <summary>Executes a non-generic application operation atomically with its audit writes.</summary>
    public static async Task<Result> ExecuteAsync(
        IUnitOfWork unitOfWork,
        Func<Task<Result>> operation,
        CancellationToken cancellationToken)
    {
        bool transactionStarted = false;
        bool rollbackAttempted = false;
        try
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);
            transactionStarted = true;

            Result result = await operation();
            if (result.IsFailure)
            {
                rollbackAttempted = true;
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                return result;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch (ConcurrencyException exception)
        {
            if (transactionStarted && !rollbackAttempted)
            {
                rollbackAttempted = true;
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
            }

            return Result.Failure(exception.Error);
        }
        catch
        {
            if (transactionStarted && !rollbackAttempted)
            {
                rollbackAttempted = true;
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transactionStarted)
                await unitOfWork.EndTransactionAsync(cancellationToken);
        }
    }

    /// <summary>Executes a typed application operation atomically with its audit writes.</summary>
    public static async Task<Result<T>> ExecuteAsync<T>(
        IUnitOfWork unitOfWork,
        Func<Task<Result<T>>> operation,
        CancellationToken cancellationToken)
    {
        bool transactionStarted = false;
        bool rollbackAttempted = false;
        try
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);
            transactionStarted = true;

            Result<T> result = await operation();
            if (result.IsFailure)
            {
                rollbackAttempted = true;
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                return result;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch (ConcurrencyException exception)
        {
            if (transactionStarted && !rollbackAttempted)
            {
                rollbackAttempted = true;
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
            }

            return Result<T>.Failure(exception.Error);
        }
        catch
        {
            if (transactionStarted && !rollbackAttempted)
            {
                rollbackAttempted = true;
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transactionStarted)
                await unitOfWork.EndTransactionAsync(cancellationToken);
        }
    }
}
