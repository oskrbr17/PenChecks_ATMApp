using Atm.Domain;

namespace Atm.Application;

public interface IAccountRepository
{
    Task<IReadOnlyList<Account>> GetAllAsync(CancellationToken ct = default);

    Task<Account> GetAsync(string id, CancellationToken ct = default);

    Task SaveAsync(Account account, CancellationToken ct = default);
}
