using Atm.Application;
using Atm.Domain;
using Atm.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Atm.Tests;

public class AtmServiceTests
{
    private static AtmService Create() => new(
        new InMemoryAccountRepository(
        [
            new Account("checking", "Checking", 1000m),
            new Account("savings", "Savings", 500m)
        ]),
        TimeProvider.System,
        new OperationGate(),
        NullLogger<AtmService>.Instance);

    [Fact]
    public async Task Transfer_MovesMoney_AndRecordsBothSides()
    {
        var atm = Create();

        var result = await atm.TransferAsync("checking", "savings", 200m);

        Assert.Equal(800m, result.From.Balance);
        Assert.Equal(700m, result.To.Balance);

        var out1 = Assert.Single(await atm.GetHistoryAsync("checking"));
        var in1 = Assert.Single(await atm.GetHistoryAsync("savings"));
        Assert.Equal("TransferOut", out1.Type);
        Assert.Equal("TransferIn", in1.Type);
    }

    [Fact]
    public async Task Transfer_WithInsufficientFunds_ChangesNothing()
    {
        var atm = Create();

        await Assert.ThrowsAsync<InsufficientFundsException>(() =>
            atm.TransferAsync("checking", "savings", 5000m));

        var accounts = await atm.GetAccountsAsync();
        Assert.Equal(1000m, accounts.Single(a => a.Id == "checking").Balance);
        Assert.Equal(500m, accounts.Single(a => a.Id == "savings").Balance);
        Assert.Empty(await atm.GetHistoryAsync("checking"));
        Assert.Empty(await atm.GetHistoryAsync("savings"));
    }

    [Fact]
    public async Task Transfer_ToSameAccount_Throws()
    {
        var atm = Create();

        await Assert.ThrowsAsync<SameAccountTransferException>(() =>
            atm.TransferAsync("checking", "checking", 10m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task BlankAccountId_IsTreatedAsNotFound(string? id)
    {
        var atm = Create();

        await Assert.ThrowsAsync<AccountNotFoundException>(() => atm.DepositAsync(id!, 10m));
    }

    [Fact]
    public async Task UnknownAccount_Throws()
    {
        var atm = Create();

        await Assert.ThrowsAsync<AccountNotFoundException>(() => atm.DepositAsync("nope", 10m));
        await Assert.ThrowsAsync<AccountNotFoundException>(() => atm.TransferAsync("checking", "nope", 10m));
    }

    [Fact]
    public async Task History_IsNewestFirst()
    {
        var atm = Create();

        await atm.DepositAsync("checking", 10m);
        await atm.WithdrawAsync("checking", 5m);

        var history = await atm.GetHistoryAsync("checking");
        Assert.Equal(new[] { "Withdrawal", "Deposit" }, history.Select(h => h.Type));
    }

    [Fact]
    public async Task ConcurrentWithdrawals_NeverOverdraw()
    {
        var atm = Create(); // checking = 1000

        var attempts = Enumerable.Range(0, 50).Select(async _ =>
        {
            try { await atm.WithdrawAsync("checking", 100m); return true; }
            catch (InsufficientFundsException) { return false; }
        });
        var succeeded = (await Task.WhenAll(attempts)).Count(ok => ok);

        var balance = (await atm.GetAccountsAsync()).Single(a => a.Id == "checking").Balance;
        Assert.Equal(10, succeeded);
        Assert.Equal(0m, balance);
    }
}
