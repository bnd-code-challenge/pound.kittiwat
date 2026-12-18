using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Accounts.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Api.Tests.Infrastructure;

public class CorrelationIdTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly CapturingLoggerProvider _logs = new();
    private readonly HttpClient _client;

    public CorrelationIdTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Database:InMemoryDatabaseName", Guid.NewGuid().ToString());
            b.ConfigureLogging(l => l.AddProvider(_logs));
        }).CreateClient();
    }

    [Fact]
    public async Task IncomingCorrelationId_IsEchoedInResponse()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "abc-123");

        var response = await _client.SendAsync(request);

        Assert.Equal("abc-123", response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
    }

    [Fact]
    public async Task MissingCorrelationId_IsGenerated()
    {
        var response = await _client.GetAsync("/health");

        var id = response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single();
        Assert.True(Guid.TryParse(id, out _));
    }

    [Theory]
    [InlineData("bad value with spaces")]
    [InlineData("<script>")]
    public void UnsafeCorrelationId_IsReplaced(string incoming)
    {
        var resolved = CorrelationIdMiddleware.ResolveCorrelationId(incoming);

        Assert.NotEqual(incoming, resolved);
        Assert.True(Guid.TryParse(resolved, out _));
    }

    [Fact]
    public void TooLongCorrelationId_IsReplaced()
    {
        Assert.True(Guid.TryParse(CorrelationIdMiddleware.ResolveCorrelationId(new string('a', 65)), out _));
    }

    [Fact]
    public async Task EveryHandlerLogLine_CarriesCorrelationIdAndTraceId()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/accounts")
        {
            Content = JsonContent.Create(new { firstName = "John", lastName = "Doe" }),
        };
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-42");

        await _client.SendAsync(request);

        var appLogs = _logs.Entries
            .Where(e => e.Category.StartsWith("Banking.", StringComparison.Ordinal) && e.Scope.ContainsKey("CorrelationId"))
            .Where(e => (string?)e.Scope["CorrelationId"] == "corr-42")
            .ToList();

        Assert.Contains(appLogs, e => e.Message.StartsWith("Starting CreateAccountCommand", StringComparison.Ordinal));
        Assert.Contains(appLogs, e => e.Message.StartsWith("Created account", StringComparison.Ordinal));
        Assert.All(appLogs, e => Assert.Matches("^[0-9a-f]{32}$", (string?)e.Scope["TraceId"]));
    }

    [Fact]
    public async Task ProblemDetailsTraceId_IsW3CTraceId()
    {
        var response = await _client.GetAsync($"/accounts/{Guid.NewGuid()}");

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Matches("^[0-9a-f]{32}$", json.RootElement.GetProperty("traceId").GetString());
    }

    /// <summary>Test logger that records each message with the values of all active scopes.</summary>
    private sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

        public ConcurrentQueue<(string Category, string Message, Dictionary<string, object?> Scope)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, this);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(string category, CapturingLoggerProvider provider) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => provider._scopes.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var scope = new Dictionary<string, object?>();
                provider._scopes.ForEachScope((s, dict) =>
                {
                    if (s is IEnumerable<KeyValuePair<string, object>> pairs)
                    {
                        foreach (var (key, value) in pairs)
                        {
                            dict[key] = value;
                        }
                    }
                }, scope);

                provider.Entries.Enqueue((category, formatter(state, exception), scope));
            }
        }
    }
}
