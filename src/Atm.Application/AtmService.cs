using Atm.Domain;
using Microsoft.Extensions.Logging;

namespace Atm.Application;

/// <summary>
/// Use-case orchestration: load aggregate(s), invoke domain behaviour, persist, return a snapshot.
/// Business rules stay in <see cref="Account"/>; this class owns only coordination, concurrency
/// (via <see cref="OperationGate"/>) and audit logging.
/// </summary>
public sealed class AtmService(
    IAccountRepository accounts,
    TimeProvider clock,
    OperationGate gate,
    ILogger<AtmService> logger) : IAtmService
{
    public Task<IReadOnlyList<AccountSummary>> GetAccountsAsync(CancellationToken ct = default) =>
        gate.RunAsync<IReadOnlyList<AccountSummary>>(async () =>
            (await accounts.GetAllAsync(ct)).Select(AccountSummary.From).ToList(), ct);

    public Task<IReadOnlyList<TransactionSummary>> GetHistoryAsync(string accountId, CancellationToken ct = default) =>
        gate.RunAsync<IReadOnlyList<TransactionSummary>>(async () =>
        {
            var account = await accounts.GetAsync(accountId, ct);

            // The ledger is append-only and ordered by Sequence, so reversing it gives newest-first
            // without relying on timestamps (which can tie within the same clock tick).
            return account.Transactions
                .OrderByDescending(t => t.Sequence)
                .Select(TransactionSummary.From)
                .ToList();
        }, ct);

    public Task<AccountSummary> DepositAsync(string accountId, decimal amount, CancellationToken ct = default) =>
        gate.RunAsync(async () =>
        {
            var account = await accounts.GetAsync(accountId, ct);
            account.Deposit(amount, clock.GetUtcNow());
            await accounts.SaveAsync(account, ct);

            logger.LogInformation("Deposited {Amount} into {AccountId}; balance {Balance}", amount, account.Id, account.Balance);
            return AccountSummary.From(account);
        }, ct);

    public Task<AccountSummary> WithdrawAsync(string accountId, decimal amount, CancellationToken ct = default) =>
        gate.RunAsync(async () =>
        {
            var account = await accounts.GetAsync(accountId, ct);
            account.Withdraw(amount, clock.GetUtcNow());
            await accounts.SaveAsync(account, ct);

            logger.LogInformation("Withdrew {Amount} from {AccountId}; balance {Balance}", amount, account.Id, account.Balance);
            return AccountSummary.From(account);
        }, ct);

    public Task<TransferResult> TransferAsync(string fromId, string toId, decimal amount, CancellationToken ct = default) =>
        gate.RunAsync(async () =>
        {
            var from = await accounts.GetAsync(fromId, ct);
            var to = await accounts.GetAsync(toId, ct);

            var now = clock.GetUtcNow();
            var transferId = Guid.NewGuid();

            // Debit first: it performs all validation (amount, same-account, funds) and throws
            // before any state changes. The credit that follows cannot fail for a validated amount.
            from.TransferOut(amount, to, now, transferId);
            to.TransferIn(amount, from, now, transferId);

            // Both legs are persisted together: the EF repository flushes every tracked change in a
            // single SaveChanges (one DB transaction), so a transfer is all-or-nothing.
            await accounts.SaveAsync(from, ct);
            await accounts.SaveAsync(to, ct);

            logger.LogInformation(
                "Transferred {Amount} from {From} to {To} (transfer {TransferId})", amount, from.Id, to.Id, transferId);
            return new TransferResult(AccountSummary.From(from), AccountSummary.From(to), amount);
        }, ct);
}
