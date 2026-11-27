using Atm.Application;
using Atm.Domain;
using Microsoft.EntityFrameworkCore;

namespace Atm.Infrastructure;

/// <summary>
/// EF Core adapter for <see cref="IAccountRepository"/>. Registered per request (scoped) because
/// <see cref="AtmDbContext"/> is not thread-safe.
/// </summary>
public sealed class EfAccountRepository(AtmDbContext db) : IAccountRepository
{
    public async Task<IReadOnlyList<Account>> GetAllAsync(CancellationToken ct = default) =>
        await db.Accounts
            .Include(a => a.Transactions.OrderBy(t => t.Sequence))
            .OrderBy(a => a.Name)
            .ToListAsync(ct);

    public async Task<Account> GetAsync(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new AccountNotFoundException(id ?? string.Empty);

        var key = id.Trim().ToLowerInvariant();
        var account = await db.Accounts
            .Include(a => a.Transactions.OrderBy(t => t.Sequence))
            .SingleOrDefaultAsync(a => a.Id == key, ct);

        return account ?? throw new AccountNotFoundException(id);
    }

    // The context tracks the aggregates loaded above, so one SaveChanges commits every pending
    // change (e.g. both legs of a transfer) in a single database transaction.
    public Task SaveAsync(Account account, CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
