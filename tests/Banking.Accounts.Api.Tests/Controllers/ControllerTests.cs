using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Accounts.Application.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Banking.Accounts.Api.Tests.Controllers;

public class ControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory
            .WithWebHostBuilder(b => b.UseSetting("Database:InMemoryDatabaseName", Guid.NewGuid().ToString()))
            .CreateClient();
    }

    private async Task<AccountResponse> CreateAccountAsync(string firstName = "John", string lastName = "Doe")
    {
        var response = await _client.PostAsJsonAsync("/accounts", new { firstName, lastName });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AccountResponse>())!;
    }

    private async Task<AccountResponse> GetAccountAsync(Guid id) =>
        (await _client.GetFromJsonAsync<AccountResponse>($"/accounts/{id}"))!;

    [Fact]
    public async Task CreateAccount_Returns201_WithNlIban()
    {
        var account = await CreateAccountAsync();

        Assert.StartsWith("NL", account.Iban);
        Assert.Equal("EUR", account.Currency);
        Assert.Equal(0m, account.Balance);
        var fetched = await GetAccountAsync(account.Id);
        Assert.Equal(account.Id, fetched.Id);
        Assert.Equal("John", fetched.FirstName);
    }

    [Fact]
    public async Task CreateAccount_MissingName_Returns400WithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/accounts", new { firstName = "", lastName = "Doe" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("firstName", out _));
    }

    [Fact]
    public async Task Deposit_1000_Credits999()
    {
        var account = await CreateAccountAsync();

        var response = await _client.PostAsJsonAsync($"/accounts/{account.Id}/deposits", new { amount = 1000m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tx = (await response.Content.ReadFromJsonAsync<TransactionResponse>())!;
        Assert.Equal(1m, tx.Fee);
        Assert.Equal(999m, tx.NetAmount);
        Assert.Equal(999m, (await GetAccountAsync(account.Id)).Balance);
        Assert.Contains("\"netAmount\":999.00", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Deposit_With3Decimals_Returns400()
    {
        var account = await CreateAccountAsync();

        var response = await _client.PostAsJsonAsync($"/accounts/{account.Id}/deposits", new { amount = 10.555m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Deposit_UnknownAccount_Returns404()
    {
        var response = await _client.PostAsJsonAsync($"/accounts/{Guid.NewGuid()}/deposits", new { amount = 10m });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Transfer_1000_ReceiverGets999()
    {
        var a = await CreateAccountAsync("Alice", "A");
        var b = await CreateAccountAsync("Bob", "B");
        await _client.PostAsJsonAsync($"/accounts/{a.Id}/deposits", new { amount = 2000m }); // balance 1998

        var response = await _client.PostAsJsonAsync("/transfers", new { fromAccountId = a.Id, toAccountId = b.Id, amount = 1000m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(998m, (await GetAccountAsync(a.Id)).Balance);
        Assert.Equal(999m, (await GetAccountAsync(b.Id)).Balance);
    }

    [Fact]
    public async Task Transfer_InsufficientFunds_Returns400()
    {
        var a = await CreateAccountAsync();
        var b = await CreateAccountAsync();

        var response = await _client.PostAsJsonAsync("/transfers", new { fromAccountId = a.Id, toAccountId = b.Id, amount = 10m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Account.InsufficientFunds", json.RootElement.GetProperty("code").GetString());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
