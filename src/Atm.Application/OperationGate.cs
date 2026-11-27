namespace Atm.Application;

/// <summary>
/// Process-wide mutual exclusion for ATM operations. Registered as a singleton so it is shared by
/// every request even when <see cref="AtmService"/> and its repository are scoped (as with EF Core).
/// </summary>
/// <remarks>
/// Fits a single-instance, single-user app. With several instances this must become optimistic
/// concurrency (row version) or database transactions — a process-local lock cannot protect those.
/// </remarks>
public sealed class OperationGate
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            return await action();
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
