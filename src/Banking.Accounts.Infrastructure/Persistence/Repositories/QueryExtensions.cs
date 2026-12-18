using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence.Repositories;

internal static class QueryExtensions
{
    public static IQueryable<TEntity> Including<TEntity>(this IQueryable<TEntity> query, Expression<Func<TEntity, object>>[] includes)
        where TEntity : class =>
        includes.Aggregate(query, (current, include) => current.Include(include));

    /// <summary>Builds "e => e.{PrimaryKey} == id" for any entity with a single-column key.</summary>
    public static Expression<Func<TEntity, bool>> KeyEquals<TEntity>(this DbContext db, object id)
    {
        var key = db.Model.FindEntityType(typeof(TEntity))?.FindPrimaryKey()?.Properties.Single()
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} has no single-column primary key.");

        var entity = Expression.Parameter(typeof(TEntity), "e");
        var body = Expression.Equal(
            Expression.Property(entity, key.PropertyInfo!),
            Expression.Constant(id, key.ClrType));

        return Expression.Lambda<Func<TEntity, bool>>(body, entity);
    }
}
