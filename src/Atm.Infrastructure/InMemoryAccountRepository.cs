using System.Collections.Concurrent;
using Atm.Application;
using Atm.Domain;

namespace Atm.Infrastructure;

public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly ConcurrentDictionary<string, Account> _accounts;
    private readonly List<string> _order;

    public InMemoryAccountRepository(IEnumerable<Account> seed)
    {
        var list = seed.ToList();
        _order = list.Select(a => a.Id).ToList();
        _accounts = new ConcurrentDictionary<string, Account>(
            list.ToDictionary(a => a.Id), StringComparer.OrdinalIgnoreCase);
    }

    public Task<IReadOnlyList<Account>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Account>>(_order.Select(id => _accounts[id]).ToList());

    public Task<Account> GetAsync(string id, CancellationToken ct = default) =>
        !string.IsNullOrWhiteSpace(id) && _accounts.TryGetValue(id.Trim(), out var account)
            ? Task.FromResult(account)
            : throw new AccountNotFoundException(id ?? string.Empty);

    // nothing to flush: entities are kept by reference
    public Task SaveAsync(Account account, CancellationToken ct = default)
    {
        _accounts[account.Id] = account;
        return Task.CompletedTask;
    }
}
