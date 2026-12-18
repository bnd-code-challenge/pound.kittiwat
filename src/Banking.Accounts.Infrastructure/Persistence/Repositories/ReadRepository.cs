using System.Linq.Expressions;
using Banking.Accounts.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence.Repositories;

/// <summary>Generic read-only repository on the replica database (no tracking is the context default).</summary>
internal sealed class ReadRepository<TEntity>(AccountsReadDbContext db) : IReadRepository<TEntity>
    where TEntity : class
{
    private readonly DbSet<TEntity> _set = db.Set<TEntity>();

    // FindAsync always tracks, so the key lookup is a normal (no-tracking) query.
    public Task<TEntity?> GetByIdAsync(object id, CancellationToken cancellationToken = default) =>
        _set.FirstOrDefaultAsync(db.KeyEquals<TEntity>(id), cancellationToken);

    public Task<TEntity?> FirstOrDefaultAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default,
        params Expression<Func<TEntity, object>>[] includes) =>
        _set.Including(includes).FirstOrDefaultAsync(predicate, cancellationToken);

    public async Task<IReadOnlyList<TEntity>> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default,
        params Expression<Func<TEntity, object>>[] includes) =>
        await _set.Including(includes).Where(predicate).ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) =>
        _set.AnyAsync(predicate, cancellationToken);
}
