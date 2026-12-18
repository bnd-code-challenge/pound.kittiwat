using System.Diagnostics;
using Banking.Accounts.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Behaviors;

/// <summary>
/// Logs every request automatically: before it starts, after it finishes (or fails), and how long it took.
/// Runs before validation, so rejected requests are logged too.
/// </summary>
internal sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        logger.LogInformation("Starting {RequestName}", requestName);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var response = await next(cancellationToken);

            if (response.IsSuccess)
            {
                logger.LogInformation("Completed {RequestName} successfully in {ElapsedMs} ms", requestName, stopwatch.ElapsedMilliseconds);
            }
            else
            {
                logger.LogWarning(
                    "Completed {RequestName} with error {ErrorCode} ({ErrorType}): {ErrorDescription} in {ElapsedMs} ms",
                    requestName, response.Error.Code, response.Error.Type, response.Error.Description, stopwatch.ElapsedMilliseconds);
            }

            return response;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{RequestName} threw an unexpected exception after {ElapsedMs} ms", requestName, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
