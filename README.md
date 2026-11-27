# ATM Application

A single-user web ATM with two accounts (Checking, Savings): deposit, withdraw, transfer, live balances and per-account transaction history.

- **Backend:** .NET 8 / C# minimal API, Swagger/OpenAPI, health check
- **Frontend:** dependency-free HTML/CSS/JS served by the API (no build step)
- **Storage:** switchable by configuration — `InMemory` (default) or persistent `Sqlite` via EF Core

## Run

Prerequisite: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
dotnet run --project src/Atm.Api
```

- App: http://localhost:5080
- Swagger UI (Development only): http://localhost:5080/swagger
- Health: http://localhost:5080/health

Persistent storage (SQLite file `atm.db`, created and seeded on first start):

```bash
# bash / zsh
Atm__Storage__Provider=Sqlite dotnet run --project src/Atm.Api
# PowerShell
$env:Atm__Storage__Provider = "Sqlite"; dotnet run --project src/Atm.Api
```

Docker: `docker build -t atm . && docker run -p 8080:8080 atm`

## Test

```bash
dotnet test
```

Covers the domain rules, the service (including a concurrency test), the real EF Core mapping against SQLite, and the HTTP API end to end. CI (`.github/workflows/ci.yml`) builds and tests on every push.

## Configuration (`appsettings.json`)

```json
"Atm": {
  "Storage": {
    "Provider": "InMemory",                 // or "Sqlite"
    "ConnectionString": "Data Source=atm.db",
    "SeedAccounts": [
      { "Id": "checking", "Name": "Checking", "Balance": 1000 },
      { "Id": "savings",  "Name": "Savings",  "Balance": 2500 }
    ]
  }
}
```

Seed accounts are created only when the store is empty, so restarting never resets a persistent database.

## Architecture

```
src/
  Atm.Domain          Account aggregate, Transaction ledger entry, domain exceptions. No dependencies.
  Atm.Application     AtmService (use cases), IAccountRepository port, OperationGate, read-model DTOs.
  Atm.Infrastructure  Adapters: InMemoryAccountRepository, EfAccountRepository + AtmDbContext, DI wiring.
  Atm.Api             Minimal API endpoints, exception -> ProblemDetails mapping, Swagger, static frontend.
tests/Atm.Tests       Domain, service, SQLite-repository and HTTP integration tests.
```

Dependencies point inward: Api -> Application -> Domain; Infrastructure implements an Application interface. The Domain project has no framework or EF references — persistence is mapped with the fluent API in `AtmDbContext`.

**Separation of concerns**
- *Domain* owns every business rule: amounts must be positive, at most 2 decimals and ≤ $1,000,000; no overdrafts; no transfer to the same account. Balance can only change through `Account` methods, each appending an immutable ledger entry (`BalanceAfter`, per-account `Sequence`, shared `TransferId` for the two legs of a transfer).
- *Application* coordinates: load -> call domain -> save -> return a snapshot DTO, and logs each operation.
- *API* is a thin HTTP adapter. One `IExceptionHandler` converts exceptions to RFC 7807 problem responses with a stable `code`.

### API (`/api/v1`)

| Method | Path | Body |
| --- | --- | --- |
| GET | `/accounts` | |
| GET | `/accounts/{id}/transactions` (newest first) | |
| POST | `/accounts/{id}/deposit` | `{ "amount": 50.00 }` |
| POST | `/accounts/{id}/withdraw` | `{ "amount": 20.00 }` |
| POST | `/transfers` | `{ "fromAccountId": "checking", "toAccountId": "savings", "amount": 100 }` |

Account ids: `checking`, `savings` (case-insensitive).

Errors: `400` invalid amount / same-account transfer / malformed body, `404` unknown account, `422` insufficient funds, `500` unexpected (logged, details not returned):

```json
{ "status": 422, "title": "Insufficient funds", "detail": "Insufficient funds: balance is $1,000.00, requested $5,000.00.", "code": "insufficient_funds" }
```

## Design decisions and trade-offs

- **Rich domain model, thin services.** Invariants live in one place and cannot be bypassed; services never touch `Balance` directly.
- **Ports and adapters.** `IAccountRepository` has two implementations selected by configuration, proving the seam is real rather than theoretical.
- **`decimal` for money** with a 2-decimal rule in the domain. A `Money` value object is the natural next step.
- **Concurrency.** A singleton `OperationGate` serialises operations, so transfers are atomic and concurrent withdrawals cannot overdraw (tested with 50 parallel withdrawals). EF Core commits both transfer legs in one `SaveChanges` = one DB transaction. Trade-off: correct for one instance, not for a scaled-out deployment — that needs a row-version concurrency token or DB-level transactions (noted below).
- **Deterministic history.** Ledger order uses a per-account `Sequence`, not timestamps, which can tie.
- **`TimeProvider` injected** so time is testable; **ids normalised to lower case** so every provider behaves identically.
- **`EnsureCreated` instead of migrations.** Right for a self-contained exercise; a real deployment would use EF migrations.
- **No auth / multi-user**, per the brief.
- **Frontend:** plain JS written only via `textContent` (no HTML injection); UX kept deliberately small.

## What I'd do next

- EF migrations and an optimistic-concurrency token on `Account` for multi-instance deployments.
- `Money` value object; configurable per-transaction and daily limits.
- Idempotency keys on POSTs to guard against double submits.
- History pagination; frontend component tests.
