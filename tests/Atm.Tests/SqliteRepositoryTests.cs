using Atm.Application;
using Atm.Domain;
using Atm.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Atm.Tests;

/// <summary>
/// Exercises the real EF Core mapping against an in-memory SQLite database. Each operation uses a
/// fresh DbContext, mirroring one-context-per-request, to prove state really round-trips through the store.
/// </summary>
public sealed class SqliteRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly OperationGate _gate = new();

    public SqliteRepositoryTests()
    {
        _connection.Open(); // an in-memory SQLite database lives only as long as its connection

        using var db = NewContext();
        db.Database.EnsureCreated();
        db.Accounts.AddRange(new Account("checking", "Checking", 1000m), new Account("savings", "Savings", 500m));
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    private AtmDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AtmDbContext>().UseSqlite(_connection).Options);

    private AtmService NewService(AtmDbContext db) =>
        new(new EfAccountRepository(db), TimeProvider.System, _gate, NullLogger<AtmService>.Instance);

    [Fact]
    public async Task Operations_ArePersisted_AndHistoryKeepsLedgerOrder()
    {
        using (var db = NewContext())
        {
            var atm = NewService(db);
            await atm.DepositAsync("checking", 10m);
            await atm.WithdrawAsync("checking", 5m);
            await atm.TransferAsync("checking", "savings", 100m);
        }

        using var verify = NewContext();
        var reader = NewService(verify);

        var accounts = await reader.GetAccountsAsync();
        Assert.Equal(905m, accounts.Single(a => a.Id == "checking").Balance);
        Assert.Equal(600m, accounts.Single(a => a.Id == "savings").Balance);

        var history = await reader.GetHistoryAsync("checking");
        Assert.Equal(new[] { "TransferOut", "Withdrawal", "Deposit" }, history.Select(h => h.Type));
    }

    [Fact]
    public async Task FailedTransfer_PersistsNothing()
    {
        using (var db = NewContext())
        {
            await Assert.ThrowsAsync<InsufficientFundsException>(() =>
                NewService(db).TransferAsync("checking", "savings", 5000m));
        }

        using var verify = NewContext();
        var reader = NewService(verify);
        Assert.Equal(1000m, (await reader.GetAccountsAsync()).Single(a => a.Id == "checking").Balance);
        Assert.Empty(await reader.GetHistoryAsync("savings"));
    }

    [Fact]
    public async Task AccountLookup_IsCaseInsensitive_AndUnknownIdThrows()
    {
        using var db = NewContext();
        var atm = NewService(db);

        var updated = await atm.DepositAsync("CHECKING", 1m);

        Assert.Equal(1001m, updated.Balance);
        await Assert.ThrowsAsync<AccountNotFoundException>(() => atm.DepositAsync("nope", 1m));
    }

    [Fact]
    public async Task InitializeStorage_IsIdempotent_AndSeedsOnlyWhenEmpty()
    {
        var options = new StorageOptions
        {
            Provider = "Sqlite",
            SeedAccounts = [new SeedAccount { Id = "Checking", Name = "Checking", Balance = 1m }]
        };
        var services = new ServiceCollection();
        services.AddSingleton(options);
        services.AddDbContext<AtmDbContext>(o => o.UseSqlite(_connection));
        using var provider = services.BuildServiceProvider();

        // The database already holds the two accounts from the constructor: nothing must be added.
        await provider.InitializeAtmStorageAsync();
        await provider.InitializeAtmStorageAsync();

        using var db = NewContext();
        Assert.Equal(2, await db.Accounts.CountAsync());
    }
}
