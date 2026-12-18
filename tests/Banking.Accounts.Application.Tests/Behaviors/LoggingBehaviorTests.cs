using Banking.Accounts.Application.Behaviors;
using Banking.Accounts.Application.Tests.Fakes;
using Banking.Accounts.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Tests.Behaviors;

public class LoggingBehaviorTests
{
    public sealed record PingCommand : IRequest<Result<int>>;

    [Fact]
    public async Task Success_LogsStartingAndCompleted()
    {
        var logger = new ListLogger<LoggingBehavior<PingCommand, Result<int>>>();
        var behavior = new LoggingBehavior<PingCommand, Result<int>>(logger);

        await behavior.Handle(new PingCommand(), _ => Task.FromResult(Result.Success(1)), CancellationToken.None);

        Assert.Equal("Starting PingCommand", logger.Entries[0].Message);
        Assert.StartsWith("Completed PingCommand successfully in", logger.Entries[1].Message);
        Assert.All(logger.Entries, e => Assert.Equal(LogLevel.Information, e.Level));
    }

    [Fact]
    public async Task Failure_LogsWarningWithErrorCode()
    {
        var logger = new ListLogger<LoggingBehavior<PingCommand, Result<int>>>();
        var behavior = new LoggingBehavior<PingCommand, Result<int>>(logger);

        await behavior.Handle(new PingCommand(), _ => Task.FromResult(Result.Failure<int>(Error.NotFound("Ping.Missing", "Not here."))), CancellationToken.None);

        Assert.Equal(LogLevel.Warning, logger.Entries[1].Level);
        Assert.Contains("Ping.Missing", logger.Entries[1].Message);
    }

    [Fact]
    public async Task Exception_LogsErrorAndRethrows()
    {
        var logger = new ListLogger<LoggingBehavior<PingCommand, Result<int>>>();
        var behavior = new LoggingBehavior<PingCommand, Result<int>>(logger);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            behavior.Handle(new PingCommand(), _ => throw new InvalidOperationException("boom"), CancellationToken.None));

        Assert.Equal(LogLevel.Error, logger.Entries[^1].Level);
    }
}
