using System.Linq.Expressions;
using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Tests.Fakes;

/// <summary>In-memory list implementation of both generic repositories (includes are ignored).</summary>
internal sealed class FakeRepository<TEntity>(Func<TEntity, object> keySelector) : IRepository<TEntity>, IReadRepository<TEntity>
    where TEntity : class
{
    public List<TEntity> Items { get; } = [];

    public Task<TEntity?> GetByIdAsync(object id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(e => keySelector(e).Equals(id)));

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default, params Expression<Func<TEntity, object>>[] includes) =>
        Task.FromResult(Items.FirstOrDefault(predicate.Compile()));

    public Task<IReadOnlyList<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default, params Expression<Func<TEntity, object>>[] includes) =>
        Task.FromResult<IReadOnlyList<TEntity>>(Items.Where(predicate.Compile()).ToList());

    public Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(predicate.Compile()));

    public void Add(TEntity entity) => Items.Add(entity);

    public void Update(TEntity entity)
    {
    }

    public void Remove(TEntity entity) => Items.Remove(entity);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(Result.Success());
    }
}

/// <summary>Captures formatted log messages so tests can assert on them.</summary>
internal sealed class ListLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Entries.Add((logLevel, formatter(state, exception)));
}
