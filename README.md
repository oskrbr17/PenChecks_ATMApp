# ATM Application

A single-user web ATM with two accounts (Checking, Savings): deposit, withdraw, transfer, live balances and per-account transaction history.

- **Backend:** .NET 8 / C# minimal API, Swagger/OpenAPI, health check
- **Frontend:** Angular 20 (standalone components, signals, reactive forms), served by the API in production
- **Storage:** switchable by configuration — `InMemory` (default) or persistent `Sqlite` via EF Core

## Run

Prerequisites: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and Node.js 20+.

**Development (two terminals, hot reload for the UI)**

```bash
# 1) API  -> http://localhost:5080 (Swagger at /swagger, health at /health)
dotnet run --project src/Atm.Api

# 2) UI   -> http://localhost:4200 (proxies /api to the API, so no CORS setup is needed)
cd frontend
npm install
npm start
```

**Single process (what production/Docker does)**: build the UI into the API's `wwwroot`, then run the API.

```bash
cd frontend && npm install && npm run build && cd ..
dotnet run --project src/Atm.Api        # app + API at http://localhost:5080
```

Persistent storage (SQLite file `atm.db`, created and seeded on first start):

```bash
# bash / zsh
Atm__Storage__Provider=Sqlite dotnet run --project src/Atm.Api
# PowerShell
$env:Atm__Storage__Provider = "Sqlite"; dotnet run --project src/Atm.Api
```

Docker (builds the UI and the API): `docker build -t atm . && docker run -p 8080:8080 atm`

## Test

```bash
dotnet test                                   # backend
cd frontend && npx ng test --watch=false --browsers=ChromeHeadless   # frontend
```

Backend tests cover the domain rules, the service (including a concurrency test), the real EF Core mapping against SQLite, and the HTTP API end to end. Frontend specs cover the state store, the error interceptor and the form validator. CI (`.github/workflows/ci.yml`) runs both on every push.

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
  Atm.Api             Minimal API endpoints, exception -> ProblemDetails mapping, Swagger, serves the built UI.
tests/Atm.Tests       Domain, service, SQLite-repository and HTTP integration tests.
frontend/             Angular app (builds into src/Atm.Api/wwwroot).
  src/app/core          models, typed API client, error interceptor, signal-based AtmStore
  src/app/features      account-cards, transaction-form, transaction-history (standalone, OnPush)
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
- **Frontend state in one store.** `AtmStore` holds signals and is the only code that calls the API; components are presentational and OnPush. Errors are normalised once, in an HTTP interceptor, from the API's problem-details bodies (so the UI shows the server's message and never parses text).
- **Client validation mirrors the server** (positive amount, max 2 decimals, different accounts for transfers) for fast feedback; the server remains the authority.
- **Relative API URLs.** Dev uses Angular's proxy, production is same-origin (the API serves the UI), so no CORS configuration is required.
- **No router/state library.** One screen does not justify them.

## What I'd do next

- EF migrations and an optimistic-concurrency token on `Account` for multi-instance deployments.
- `Money` value object; configurable per-transaction and daily limits.
- Idempotency keys on POSTs to guard against double submits.
- History pagination; component-level frontend tests and an e2e smoke test.
