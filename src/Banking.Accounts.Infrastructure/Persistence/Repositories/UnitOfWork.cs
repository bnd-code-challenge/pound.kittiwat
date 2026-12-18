using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Infrastructure.Persistence.Repositories;

internal sealed class UnitOfWork(AccountsDbContext db, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var rows = await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Saved {RowCount} row(s) to the primary database", rows);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Save rejected: the data was changed by another request");
            return Error.Conflict("Account.ConcurrentUpdate", "The account was changed by another request. Please retry.");
        }
    }
}
