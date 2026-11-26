using System.Collections.Concurrent;
using Atm.Application;
using Atm.Domain;

namespace Atm.Infrastructure;

/// <summary>
/// Process-lifetime in-memory store. Chosen over SQLite/EF Core to keep the exercise focused on
/// design; the <see cref="IAccountRepository"/> seam means swapping it needs no change elsewhere.
/// </summary>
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
        _accounts.TryGetValue(id, out var account)
            ? Task.FromResult(account)
            : throw new AccountNotFoundException(id);

    // Entities are held by reference, so mutations are already visible. SaveAsync exists to honour
    // the port's contract; a database-backed implementation would flush changes here.
    public Task SaveAsync(Account account, CancellationToken ct = default)
    {
        _accounts[account.Id] = account;
        return Task.CompletedTask;
    }
}
