using Atm.Domain;

namespace Atm.Application;

/// <summary>
/// Use-case orchestration: load aggregate(s), invoke domain behaviour, persist, return a snapshot.
/// Business rules stay in <see cref="Account"/>; this class owns only coordination and concurrency.
/// </summary>
public sealed class AtmService(IAccountRepository accounts, TimeProvider clock) : IAtmService
{
    // A single-user ATM does not need fine-grained locking. One gate makes every operation
    // (especially transfers, which touch two accounts) atomic with respect to every other,
    // including reads, so history/balances are never observed half-updated.
    // Trade-off: serialises all requests. Replace with per-account locks or DB transactions
    // if this ever needs real throughput.
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task<IReadOnlyList<AccountSummary>> GetAccountsAsync(CancellationToken ct = default) =>
        WithGateAsync<IReadOnlyList<AccountSummary>>(async () =>
            (await accounts.GetAllAsync(ct)).Select(AccountSummary.From).ToList(), ct);

    public Task<IReadOnlyList<TransactionSummary>> GetHistoryAsync(string accountId, CancellationToken ct = default) =>
        WithGateAsync<IReadOnlyList<TransactionSummary>>(async () =>
        {
            var account = await accounts.GetAsync(accountId, ct);
            // The ledger is append-only, so reversing it gives newest-first without relying on
            // timestamps (which can tie within the same clock tick).
            return account.Transactions
                .Reverse()
                .Select(TransactionSummary.From)
                .ToList();
        }, ct);

    public Task<AccountSummary> DepositAsync(string accountId, decimal amount, CancellationToken ct = default) =>
        WithGateAsync(async () =>
        {
            var account = await accounts.GetAsync(accountId, ct);
            account.Deposit(amount, clock.GetUtcNow());
            await accounts.SaveAsync(account, ct);
            return AccountSummary.From(account);
        }, ct);

    public Task<AccountSummary> WithdrawAsync(string accountId, decimal amount, CancellationToken ct = default) =>
        WithGateAsync(async () =>
        {
            var account = await accounts.GetAsync(accountId, ct);
            account.Withdraw(amount, clock.GetUtcNow());
            await accounts.SaveAsync(account, ct);
            return AccountSummary.From(account);
        }, ct);

    public Task<TransferResult> TransferAsync(string fromId, string toId, decimal amount, CancellationToken ct = default) =>
        WithGateAsync(async () =>
        {
            var from = await accounts.GetAsync(fromId, ct);
            var to = await accounts.GetAsync(toId, ct);

            var now = clock.GetUtcNow();
            var transferId = Guid.NewGuid();

            // Debit first: it performs all validation (amount, same-account, funds) and throws
            // before any state changes. The credit that follows cannot fail for a validated amount.
            from.TransferOut(amount, to, now, transferId);
            to.TransferIn(amount, from, now, transferId);

            await accounts.SaveAsync(from, ct);
            await accounts.SaveAsync(to, ct);

            return new TransferResult(AccountSummary.From(from), AccountSummary.From(to), amount);
        }, ct);

    private async Task<T> WithGateAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            return await action();
        }
        finally
        {
            _gate.Release();
        }
    }
}
