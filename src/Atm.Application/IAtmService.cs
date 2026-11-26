namespace Atm.Application;

/// <summary>The ATM's use cases. The API layer depends only on this interface.</summary>
public interface IAtmService
{
    Task<IReadOnlyList<AccountSummary>> GetAccountsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TransactionSummary>> GetHistoryAsync(string accountId, CancellationToken ct = default);
    Task<AccountSummary> DepositAsync(string accountId, decimal amount, CancellationToken ct = default);
    Task<AccountSummary> WithdrawAsync(string accountId, decimal amount, CancellationToken ct = default);
    Task<TransferResult> TransferAsync(string fromAccountId, string toAccountId, decimal amount, CancellationToken ct = default);
}
