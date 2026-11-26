# ATM Application

A single-user web ATM with two accounts (Checking, Savings). Supports deposit, withdraw and transfer, with live balances and per-account transaction history.

- **Backend:** .NET 8 / C# minimal API
- **Frontend:** dependency-free HTML/CSS/JS served by the API (no build step)
- **Storage:** in-memory (resets on restart; seeded with Checking $1,000 and Savings $2,500)

## Run

Prerequisite: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
dotnet run --project src/Atm.Api
```

Open the URL printed in the console (typically http://localhost:5000 or the port in `launchSettings`/console output).

## Test

```bash
dotnet test
```

## Architecture

```
src/
  Atm.Domain          Account aggregate, Transaction, domain exceptions. No dependencies.
  Atm.Application     AtmService (use cases), IAccountRepository port, read-model DTOs.
  Atm.Infrastructure  InMemoryAccountRepository (adapter for the port).
  Atm.Api             Minimal API endpoints, exception -> ProblemDetails mapping, static frontend.
tests/Atm.Tests       Domain, service and HTTP integration tests.
```

Dependencies point inward: Api -> Application -> Domain, with Infrastructure implementing an Application interface.

**Separation of concerns**
- *Domain* owns every business rule: amounts must be positive, at most 2 decimal places and ≤ $1,000,000; no overdrafts; no transfer to the same account. Balance can only change through `Account` methods, each of which appends an immutable ledger entry (with `BalanceAfter`).
- *Application* coordinates: load → call domain → save → return a snapshot DTO.
- *API* is a thin HTTP adapter. One `IExceptionHandler` converts exceptions to RFC 7807 problem responses with a stable `code` field.

### API

| Method | Path | Body |
| --- | --- | --- |
| GET | `/api/accounts` | |
| GET | `/api/accounts/{id}/transactions` (newest first) | |
| POST | `/api/accounts/{id}/deposit` | `{ "amount": 50.00 }` |
| POST | `/api/accounts/{id}/withdraw` | `{ "amount": 20.00 }` |
| POST | `/api/transfers` | `{ "fromAccountId": "checking", "toAccountId": "savings", "amount": 100 }` |

Account ids: `checking`, `savings`.

Errors: `400` invalid amount / same-account transfer / malformed body, `404` unknown account, `422` insufficient funds, `500` unexpected (details logged, not returned). Example:

```json
{ "status": 422, "title": "Insufficient funds", "detail": "Insufficient funds: balance is $1,000.00, requested $5,000.00.", "code": "insufficient_funds" }
```

## Design decisions and trade-offs

- **`decimal` for money**, with a 2-decimal-place rule enforced in the domain. A `Money` value object would be the next step; I kept `decimal` to stay within scope.
- **Concurrency:** one `SemaphoreSlim` in `AtmService` serialises all operations, so a transfer is atomic and concurrent withdrawals can't overdraw (covered by a test). Simple and correct for a single-user app, but it won't scale; production would use per-account locks or DB transactions.
- **Transfer atomicity without a DB:** the debit runs first and performs all validation before mutating anything; the credit cannot fail afterwards. With a real database this becomes a single transaction.
- **Repository abstraction over a real DB:** in-memory is enough to show the seam; swapping in EF Core/SQLite only touches `Atm.Infrastructure`.
- **`TimeProvider`** is injected so timestamps are testable.
- **No auth / multi-user**, per the brief. Accounts are seeded in `Program.cs`.
- **Frontend:** plain JS, no framework or build step, to keep setup to one command. It escapes nothing manually because it only ever writes via `textContent`.

## What I'd do next

- `Money` value object; configurable per-transaction/daily limits.
- Persistent storage (SQLite + EF Core) with an optimistic-concurrency token.
- Idempotency keys on POSTs to guard against double submits.
- Pagination for history; frontend component tests.
