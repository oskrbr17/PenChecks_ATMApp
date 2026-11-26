using Atm.Domain;

namespace Atm.Application;

/// <summary>
/// Persistence port. The application layer depends on this abstraction; the concrete store
/// (in-memory today, EF Core/SQL tomorrow) lives in Atm.Infrastructure.
/// </summary>
public interface IAccountRepository
{
    Task<IReadOnlyList<Account>> GetAllAsync(CancellationToken ct = default);

    /// <exception cref="AccountNotFoundException">No account with that id.</exception>
    Task<Account> GetAsync(string id, CancellationToken ct = default);

    Task SaveAsync(Account account, CancellationToken ct = default);
}
