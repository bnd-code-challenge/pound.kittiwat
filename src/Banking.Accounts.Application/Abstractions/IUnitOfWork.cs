using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Application.Abstractions;

/// <summary>Saves all pending changes in one database transaction (primary database).</summary>
public interface IUnitOfWork
{
    /// <summary>Returns a Conflict error when the account was changed concurrently.</summary>
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default);
}
