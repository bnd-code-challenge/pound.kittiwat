using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Banking.Accounts.Api.Infrastructure;

/// <summary>
/// Gives every request a correlation id and puts it, together with the W3C trace id,
/// into a logging scope, so every log line of the request carries both.
/// - Reads "X-Correlation-ID" from the request. If missing or invalid, a new GUID is generated.
/// - Echoes the id back in the "X-Correlation-ID" response header.
/// </summary>
internal sealed partial class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName].ToString());

        context.Items[ItemKey] = correlationId;
        Activity.Current?.SetTag("correlation.id", correlationId);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        var traceId = Activity.Current?.TraceId.ToHexString() ?? string.Empty;
        using (logger.BeginScope("CorrelationId:{CorrelationId}, TraceId:{TraceId}", correlationId, traceId))
        {
            await next(context);
        }
    }

    /// <summary>Accepts only safe ids (letters, digits, - _ . :, max 64 chars) to prevent log injection.</summary>
    internal static string ResolveCorrelationId(string? incoming) =>
        !string.IsNullOrEmpty(incoming) && SafeId().IsMatch(incoming)
            ? incoming
            : Guid.NewGuid().ToString();

    [GeneratedRegex(@"^[A-Za-z0-9\-_.:]{1,64}$")]
    private static partial Regex SafeId();
}
