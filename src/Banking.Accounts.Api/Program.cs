using System.Text.Json;
using Azure.Identity;
using Banking.Accounts.Api.Infrastructure;
using Banking.Accounts.Application;
using Banking.Accounts.Infrastructure;
using Banking.Accounts.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Real environments load ConnectionStrings--Primary / ConnectionStrings--Replica from Azure Key Vault.
if (builder.Configuration["KeyVault:Uri"] is { Length: > 0 } keyVaultUri)
{
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
}

// Structured JSON logs. Scopes carry CorrelationId + TraceId on every line.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(o =>
{
    o.IncludeScopes = true;
    o.UseUtcTimestamp = true;
    o.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance = $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
        // W3C trace id: same value as in the logs and the "traceparent" header.
        context.ProblemDetails.Extensions["traceId"] =
            System.Diagnostics.Activity.Current?.TraceId.ToHexString() ?? context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
// JSON: camelCase property names in requests and responses (e.g. "firstName", "balanceAfter").
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        o.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase; // e.g. errors: { "firstName": [...] }
        o.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        o.JsonSerializerOptions.Converters.Add(new MoneyJsonConverter());
    });

// Same naming for responses written outside controllers (exception handler ProblemDetails, /health).
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
});

builder.Services
    .AddAccountsApplication()
    .AddAccountsInfrastructure(builder.Configuration);

var app = builder.Build();

// First in the pipeline, so even unhandled-exception logs carry the correlation id.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/health", () => Results.Ok("Healthy"));
app.MapControllers();

await app.Services.InitializeAccountsDatabaseAsync();

await app.RunAsync();

public partial class Program;
