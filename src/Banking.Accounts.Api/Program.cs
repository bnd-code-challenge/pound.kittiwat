using Azure.Identity;
using Banking.Accounts.Api.Infrastructure;
using Banking.Accounts.Application;
using Banking.Accounts.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Real environments load ConnectionStrings--Primary / ConnectionStrings--Replica from Azure Key Vault.
if (builder.Configuration["KeyVault:Uri"] is { Length: > 0 } keyVaultUri)
{
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
}

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance = $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services
    .AddAccountsApplication()
    .AddAccountsInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/health", () => Results.Ok("Healthy"));

app.Run();

public partial class Program;
