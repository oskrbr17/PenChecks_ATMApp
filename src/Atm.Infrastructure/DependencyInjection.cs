using Atm.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Atm.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the storage provider selected by <paramref name="options"/>.</summary>
    public static IServiceCollection AddAtmInfrastructure(this IServiceCollection services, StorageOptions options)
    {
        services.AddSingleton(options);

        switch (options.Provider.Trim().ToLowerInvariant())
        {
            case "inmemory":
                services.AddSingleton<IAccountRepository>(_ =>
                    new InMemoryAccountRepository(options.SeedAccounts.Select(s => s.ToAccount())));
                break;

            case "sqlite":
                services.AddDbContext<AtmDbContext>(o => o.UseSqlite(options.ConnectionString));
                services.AddScoped<IAccountRepository, EfAccountRepository>();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown storage provider '{options.Provider}'. Supported values: InMemory, Sqlite.");
        }

        return services;
    }

    /// <summary>
    /// Creates the schema and seeds the configured accounts when the store is empty.
    /// A no-op for the in-memory provider (it is seeded at construction). Idempotent.
    /// </summary>
    public static async Task InitializeAtmStorageAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetService<AtmDbContext>();
        if (db is null)
            return;

        await db.Database.EnsureCreatedAsync(ct);

        if (await db.Accounts.AnyAsync(ct))
            return;

        var options = scope.ServiceProvider.GetRequiredService<StorageOptions>();
        db.Accounts.AddRange(options.SeedAccounts.Select(s => s.ToAccount()));
        await db.SaveChangesAsync(ct);
    }
}
