using System.Linq.Expressions;
using Banking.Accounts.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence.Repositories;

/// <summary>Generic repository on the primary database (tracked).</summary>
internal sealed class Repository<TEntity>(AccountsDbContext db) : IRepository<TEntity>
    where TEntity : class
{
    private readonly DbSet<TEntity> _set = db.Set<TEntity>();

    public async Task<TEntity?> GetByIdAsync(object id, CancellationToken cancellationToken = default) =>
        await _set.FindAsync([id], cancellationToken);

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

    public void Add(TEntity entity) => _set.Add(entity);

    public void Update(TEntity entity) => _set.Update(entity);

    public void Remove(TEntity entity) => _set.Remove(entity);
}
