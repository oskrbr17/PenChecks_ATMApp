using Atm.Application;

namespace Atm.Api.Endpoints;

public sealed record AmountRequest(decimal Amount);

public sealed record TransferRequest(string FromAccountId, string ToAccountId, decimal Amount);

/// <summary>Thin HTTP adapter: bind, delegate to <see cref="IAtmService"/>, shape the response. No business logic.</summary>
public static class AtmEndpoints
{
    public static IEndpointRouteBuilder MapAtmEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/accounts", async (IAtmService atm, CancellationToken ct) =>
            Results.Ok(await atm.GetAccountsAsync(ct)));

        api.MapGet("/accounts/{id}/transactions", async (string id, IAtmService atm, CancellationToken ct) =>
            Results.Ok(await atm.GetHistoryAsync(id, ct)));

        api.MapPost("/accounts/{id}/deposit", async (string id, AmountRequest body, IAtmService atm, CancellationToken ct) =>
            Results.Ok(await atm.DepositAsync(id, body.Amount, ct)));

        api.MapPost("/accounts/{id}/withdraw", async (string id, AmountRequest body, IAtmService atm, CancellationToken ct) =>
            Results.Ok(await atm.WithdrawAsync(id, body.Amount, ct)));

        api.MapPost("/transfers", async (TransferRequest body, IAtmService atm, CancellationToken ct) =>
            Results.Ok(await atm.TransferAsync(body.FromAccountId, body.ToAccountId, body.Amount, ct)));

        return app;
    }
}
