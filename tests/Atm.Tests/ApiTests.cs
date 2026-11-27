using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Atm.Tests;

public class ApiTests
{
    // A fresh factory per test gives each test its own in-memory state.
    private static (WebApplicationFactory<Program> Factory, HttpClient Client) Start()
    {
        var factory = new WebApplicationFactory<Program>();
        return (factory, factory.CreateClient());
    }

    [Fact]
    public async Task GetAccounts_ReturnsTwoSeededAccounts()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var accounts = await client.GetFromJsonAsync<JsonElement>("/api/v1/accounts");

        Assert.Equal(2, accounts.GetArrayLength());
    }

    [Fact]
    public async Task Deposit_ReturnsUpdatedBalance()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/v1/accounts/checking/deposit", new { amount = 50 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1050m, body.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Withdraw_TooMuch_Returns422WithCode()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/v1/accounts/checking/withdraw", new { amount = 999999 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("insufficient_funds", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task NegativeAmount_Returns400()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/v1/accounts/checking/deposit", new { amount = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownAccount_Returns404()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.GetAsync("/api/v1/accounts/nope/transactions");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MalformedJson_Returns400()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var content = new StringContent("{not json", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/v1/accounts/checking/deposit", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Transfer_UpdatesBothBalances()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/v1/transfers",
            new { fromAccountId = "checking", toAccountId = "savings", amount = 100 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(900m, body.GetProperty("from").GetProperty("balance").GetDecimal());
        Assert.Equal(2600m, body.GetProperty("to").GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Transfer_WithMissingAccountIds_Returns404()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/v1/transfers", new { amount = 10 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var (factory, client) = Start();
        using var _ = factory;

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
