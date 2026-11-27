using Atm.Application;
using Microsoft.AspNetCore.Mvc;

namespace Atm.Api.Endpoints;

public sealed record AmountRequest(decimal Amount);

public sealed record TransferRequest(string FromAccountId, string ToAccountId, decimal Amount);

/// <summary>Thin HTTP adapter: bind, delegate to <see cref="IAtmService"/>, shape the response. No business logic.</summary>
public static class AtmEndpoints
{
    public static IEndpointRouteBuilder MapAtmEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").WithTags("ATM");

        api.MapGet("/accounts", async (IAtmService atm, CancellationToken ct) =>
                Results.Ok(await atm.GetAccountsAsync(ct)))
            .WithName("GetAccounts")
            .WithSummary("List both accounts with their current balances.")
            .Produces<IReadOnlyList<AccountSummary>>();

        api.MapGet("/accounts/{id}/transactions", async (string id, IAtmService atm, CancellationToken ct) =>
                Results.Ok(await atm.GetHistoryAsync(id, ct)))
            .WithName("GetTransactions")
            .WithSummary("Transaction history for one account, newest first.")
            .Produces<IReadOnlyList<TransactionSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/accounts/{id}/deposit", async (string id, AmountRequest body, IAtmService atm, CancellationToken ct) =>
                Results.Ok(await atm.DepositAsync(id, body.Amount, ct)))
            .WithName("Deposit")
            .WithSummary("Deposit funds into an account.")
            .Produces<AccountSummary>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/accounts/{id}/withdraw", async (string id, AmountRequest body, IAtmService atm, CancellationToken ct) =>
                Results.Ok(await atm.WithdrawAsync(id, body.Amount, ct)))
            .WithName("Withdraw")
            .WithSummary("Withdraw funds from an account (overdrafts are rejected).")
            .Produces<AccountSummary>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapPost("/transfers", async ([FromBody] TransferRequest body, IAtmService atm, CancellationToken ct) =>
                Results.Ok(await atm.TransferAsync(body.FromAccountId, body.ToAccountId, body.Amount, ct)))
            .WithName("Transfer")
            .WithSummary("Atomically move funds between two accounts.")
            .Produces<TransferResult>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return app;
    }
}
