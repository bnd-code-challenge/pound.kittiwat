# Banking API

A small banking backend built as a **modular monolith** with **onion architecture** on **.NET 11**.

It can:

1. **Create an account**: creates a customer and a EUR account with a generated Dutch IBAN.
2. **Get an account**: returns the account, its owner and its current balance.
3. **Deposit money**: a fee is charged on every deposit.
4. **Transfer money** between two internal accounts: a fee is charged on every transfer.

> Requirement note: IBANs follow the format of https://www.randomiban.dev/nl. For now they are generated
> **locally** with the same algorithm (see [IBAN generation](#iban-generation)). The randomiban.dev API
> needs an API key and can be added later behind the same interface.

---

## Contents

- [Features and business rules](#features-and-business-rules)
- [API reference](#api-reference)
- [Errors](#errors)
- [Architecture](#architecture)
- [Database](#database)
- [Configuration](#configuration)
- [Logging](#logging)
- [Running the app](#running-the-app)
- [Tests](#tests)
- [Not built yet](#not-built-yet)

---

## Features and business rules

### Create account
- Needs `firstName` and `lastName`: both required, at most 100 characters.
- Every call creates a **new customer** plus a **new account**. One customer can own many accounts in the database.
- The account gets a unique NL IBAN, currency **EUR** and balance **0.00**.

### Deposit
- The account must exist. Otherwise **404**.
- The amount must be **greater than 0** with **at most 2 decimals**. Otherwise **400**.
- **A fee is charged on every deposit** and deducted from the deposited amount.
  - Example: deposit **1000.00** at 0.1% → fee **1.00** → balance **+999.00**.
- Only valid deposits are saved. A rejected deposit changes nothing.

### Transfer
- Both accounts must exist. Otherwise **404**.
- The amount must be **greater than 0** with **at most 2 decimals**. Otherwise **400**.
- Source and destination must be different accounts. Otherwise **400**.
- The sender must have enough balance; no overdraft. Otherwise **400** (`Account.InsufficientFunds`).
- **A fee is charged on every transfer** and deducted from what the receiver gets.
  - Example: A sends **1000.00** at 0.1% → A **−1000.00**, B **+999.00**, fee **1.00**.
- Both balances and both ledger rows are saved in **one database transaction**: all or nothing.

### Fees
- Fee rates are stored in the database (`accounts.FeeSettings`), one rate per type: `Deposit` and `Transfer`.
  An admin can change them later without a redeploy.
- Default rate: **0.1%** for both (`Rate = 0.001`).
- The fee is calculated by the system and **rounded to 2 decimals**, half away from zero.
  - Example: 0.1% of 15.55 = 0.01555 → **0.02**.

### Money
- Currency: **EUR only** for now. The `Currency` column is kept for multi-currency later.
- Amounts sent in a request with more than 2 decimals are **rejected**.
- All money values in responses are shown with **2 decimals**, e.g. `999.00`.

### Concurrency
- Each account row has a `rowversion`. If two requests change the same account at the same time,
  one succeeds and the other gets **409 Conflict** and can retry. No lost updates.

---

## API reference

Base URL when running locally: `http://localhost:5180`

| Method | Path | Purpose | Success |
|---|---|---|---|
| `POST` | `/accounts` | Create customer + account | `201 Created` |
| `GET` | `/accounts/{accountId}` | Get account + balance (reads from the replica) | `200 OK` |
| `POST` | `/accounts/{accountId}/deposits` | Deposit money (fee charged) | `200 OK` |
| `POST` | `/transfers` | Transfer between two accounts (fee charged) | `200 OK` |
| `GET` | `/health` | Health check | `200 OK` |

### Create account
```http
POST /accounts
Content-Type: application/json

{ "firstName": "Alice", "lastName": "Smith" }
```
```json
{
  "id": "01a28873-f9ad-702d-a290-cb4b10cd56dc",
  "customerId": "01a28873-f9ad-79b7-b6f1-ce0b307e89e9",
  "firstName": "Alice",
  "lastName": "Smith",
  "iban": "NL02KNAB2330290039",
  "currency": "EUR",
  "balance": 0.00,
  "createdAtUtc": "2026-12-18T09:20:31.6616376Z"
}
```

### Get account
```http
GET /accounts/01a28873-f9ad-702d-a290-cb4b10cd56dc
```
Returns the same shape as *Create account*, with the current balance.

### Deposit
```http
POST /accounts/01a28873-f9ad-702d-a290-cb4b10cd56dc/deposits
Content-Type: application/json

{ "amount": 1000 }
```
```json
{
  "id": "01a28873-fb3a-7df2-ade8-e8b5b9fb9c1a",
  "accountId": "01a28873-f9ad-702d-a290-cb4b10cd56dc",
  "type": "Deposit",
  "amount": 1000.00,
  "fee": 1.00,
  "netAmount": 999.00,
  "balanceAfter": 999.00,
  "createdAtUtc": "2026-12-18T09:20:32.0583729Z"
}
```

### Transfer
```http
POST /transfers
Content-Type: application/json

{ "fromAccountId": "…", "toAccountId": "…", "amount": 500 }
```
```json
{
  "transferId": "01a28873-fb78-77bf-8f69-0c8e43e549d9",
  "fromAccountId": "…",
  "toAccountId": "…",
  "amount": 500.00,
  "fee": 0.50,
  "netAmount": 499.50,
  "fromBalanceAfter": 499.00,
  "createdAtUtc": "2026-12-18T09:20:32.1200789Z"
}
```

---

## Errors

Every error uses the standard **ProblemDetails** format (RFC 7807, `application/problem+json`).

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "The account balance is too low for this transfer.",
  "instance": "POST /transfers",
  "traceId": "0HNQST0KOU674:00000001",
  "code": "Account.InsufficientFunds"
}
```

Validation errors also include field messages:

```json
{ "status": 400, "code": "Validation.General", "errors": { "amount": ["'Amount' must be greater than '0'."] } }
```

| Status | When | Example `code` |
|---|---|---|
| 400 | Invalid input or a business rule is broken (field keys in `errors` are camelCase) | `Validation.General`, `Account.InsufficientFunds`, `Account.SameAccount` |
| 404 | Account not found | `Account.NotFound` |
| 409 | Concurrent update of the same account, or no unique IBAN could be generated | `Account.ConcurrentUpdate`, `Account.IbanUnavailable` |
| 500 | Unexpected error. Details are shown in Development only. | `Fee.NotConfigured` |

How errors flow:
- **Expected errors** are returned as `Result` objects (Result pattern), not thrown.
- **Unexpected exceptions** are caught by `GlobalExceptionHandler` (`IExceptionHandler`), logged, and returned as a 500 ProblemDetails.

---

## Architecture

### Solution layout

```
Banking.slnx
Directory.Build.props                     # net11.0, nullable, warnings as errors
database/schema.sql                       # database schema (database-first)
src/
  Banking.Accounts.Api                    # controllers, exception handler, startup
  Banking.Accounts.Application            # commands/queries, handlers, validators, pipeline behaviors
  Banking.Accounts.Infrastructure         # EF Core, repositories, IBAN generator
  Banking.Accounts.Domain                 # entities, business rules, Result/Error
tests/
  Banking.Accounts.Api.Tests              # controller (HTTP) tests + exception handling
  Banking.Accounts.Application.Tests      # handlers, validators, pipeline behaviors
  Banking.Accounts.Infrastructure.Tests   # repositories, DB registration, IBAN generator
  Banking.Accounts.Domain.Tests           # business rules
```

### Dependencies (onion: references point inward only)

```
Api ──► Application ──► Domain
 │            ▲
 └──► Infrastructure
```

| Layer | Responsibility |
|---|---|
| **Domain** | Scaffolded entities (`Account`, `Customer`, `Transaction`, `FeeSetting`). Business rules live in `*.Rules.cs` partial classes: `Account.Deposit`, `Account.TransferTo`, fee calculation, amount rules. Also `Result` and `Error`. No dependencies. |
| **Application** | One folder per use case (`CreateAccount`, `GetAccount`, `Deposit`, `Transfer`), each with its command/query, FluentValidation validator and MediatR handler. Interfaces: `IRepository<T>`, `IReadRepository<T>`, `IUnitOfWork`, `IIbanGenerator`. |
| **Infrastructure** | EF Core contexts (primary + replica), generic repositories, unit of work, local IBAN generator, database provider switch. |
| **Api** | `BaseApiController` + `AccountsController` / `TransfersController`, ProblemDetails, exception handler, Key Vault configuration. |

### Request pipeline

```
HTTP → Controller → MediatR → LoggingBehavior → ValidationBehavior → Handler → Repository → DB
                                                       │
                                          invalid → Result failure (400)
```

### Key building blocks

| Piece | What it does |
|---|---|
| `BaseApiController` | Gives controllers `Sender` (MediatR) and `HandleResult` / `Problem(result)`, which turn a `Result` into 200 or ProblemDetails. |
| `IRepository<T>` | Shared generic repository on the **primary** DB: `GetByIdAsync`, `FirstOrDefaultAsync`, `FindAsync`, `ExistsAsync`, `Add`, `Update`, `Remove`. |
| `IReadRepository<T>` | Shared generic read-only repository on the **replica** DB. No-tracking is set as the default at registration. |
| `IUnitOfWork` | Saves all changes in one transaction. Returns a 409 `Result` on a concurrency conflict. |
| `ValidationBehavior` | Runs FluentValidation before each handler. Returns a validation `Result` without throwing. |
| `LoggingBehavior` | Logs the start, end or failure, and the duration of every request. |
| `GlobalExceptionHandler` | Catches unexpected exceptions and returns a 500 ProblemDetails. |

### Tech stack

.NET 11 · ASP.NET Core controllers · MediatR 12.5 · FluentValidation 12 · EF Core 11 (SQL Server + InMemory)
· Azure Key Vault (`Azure.Identity`) · xUnit · `Microsoft.AspNetCore.Mvc.Testing`

---

## Database

### Tables (schema `accounts`)

| Table | Purpose | Key columns |
|---|---|---|
| `Customers` | Account owners | `Id`, `FirstName`, `LastName`, `CreatedAtUtc` |
| `Accounts` | Bank accounts | `Id`, `CustomerId` (FK), `Iban` (unique), `Currency`, `Balance decimal(19,4)`, `RowVersion` |
| `Transactions` | Append-only ledger | `Id`, `AccountId` (FK), `Type` (`Deposit` / `TransferOut` / `TransferIn`), `Amount`, `Fee`, `NetAmount`, `BalanceAfter`, `TransferId`, `CounterpartyAccountId` |
| `FeeSettings` | Fee rate per type | `TransactionType` (`Deposit` / `Transfer`), `Rate decimal(9,6)`, `UpdatedAtUtc` |

A transfer writes two `Transactions` rows that share the same `TransferId`:
- `TransferOut` on the sender, with fee 0
- `TransferIn` on the receiver, carrying the fee

### Database-first workflow

The schema is defined in [`database/schema.sql`](database/schema.sql). EF entities and `AccountsDbContext` are
**generated** from the database (no migrations). Hand-written code lives in `*.Rules.cs` and
`*.Partial.cs` files, which re-scaffolding does not overwrite.

Create the local database (LocalDB):

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "CREATE DATABASE [Banking]"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d Banking -i database/schema.sql
```

Re-scaffold after changing the schema (run in `src/Banking.Accounts.Infrastructure`):

```powershell
dotnet tool restore
dotnet ef dbcontext scaffold "Server=(localdb)\MSSQLLocalDB;Database=Banking;Trusted_Connection=True;TrustServerCertificate=True" Microsoft.EntityFrameworkCore.SqlServer --schema accounts --context AccountsDbContext --context-dir Persistence --context-namespace Banking.Accounts.Infrastructure.Persistence --output-dir ../Banking.Accounts.Domain/Entities --namespace Banking.Accounts.Domain.Entities --no-onconfiguring --force
```

### Primary and replica
- **Writes** (create, deposit, transfer) use `AccountsDbContext` on `ConnectionStrings:Primary`.
- **Reads** (get account) use `AccountsReadDbContext` on `ConnectionStrings:Replica`.
  - `ApplicationIntent=ReadOnly` is forced on this connection, so Azure SQL or Always On routes it to a readable secondary.
  - No-tracking is the default.
  - Saving through this context throws.

---

## Configuration

| Setting | Values | Default |
|---|---|---|
| `Database:Provider` | `InMemory` or `SqlServer` | `InMemory` |
| `Database:InMemoryDatabaseName` | any name | `Banking` |
| `ConnectionStrings:Primary` | SQL Server connection string (writes) | required for `SqlServer` |
| `ConnectionStrings:Replica` | SQL Server connection string (reads) | required for `SqlServer` |
| `KeyVault:Uri` | `https://<vault>.vault.azure.net/` | empty = Key Vault off |

- **InMemory** (default): no database needed, and fee settings are seeded at startup. Good for development and tests.
- **SqlServer**: the app fails at startup if either connection string is missing.
- **Azure Key Vault**: when `KeyVault:Uri` is set, secrets are loaded with `DefaultAzureCredential`. Secret names:
  - `ConnectionStrings--Primary`
  - `ConnectionStrings--Replica`

  The app identity needs permission to read secrets.

Environment variable form uses `__`, e.g. `Database__Provider=SqlServer`.

---

## Logging

Built-in `ILogger` (Microsoft.Extensions.Logging) writes **structured JSON** to the console, one object per line.

### CorrelationId and TraceId on every log line

`CorrelationIdMiddleware` runs first for every request:
- It reads the **`X-Correlation-ID`** request header. If the header is missing or unsafe (allowed: letters, digits, `- _ . :`, max 64 characters), it generates a new GUID.
- It returns the same value in the **`X-Correlation-ID`** response header.
- It opens a log scope with **`CorrelationId`** and the W3C **`TraceId`** (`Activity.Current.TraceId`, the trace id from the `traceparent` header). Every log line of that request carries both: handlers, behaviors, EF Core and the exception handler.
- The `traceId` field in error responses (ProblemDetails) is the same W3C trace id, so an error a client reports can be found in the logs directly.

Example log line (shortened):

```json
{
  "Timestamp": "2026-12-18T09:31:36.693Z",
  "LogLevel": "Information",
  "Category": "Banking.Accounts.Application.Accounts.CreateAccount.CreateAccountCommandHandler",
  "Message": "Created account 01a2887d-… with IBAN NL95ABNA4185694253 for customer 01a2887d-…",
  "State": { "AccountId": "01a2887d-…", "Iban": "NL95ABNA4185694253", "CustomerId": "01a2887d-…" },
  "Scopes": [
    { "SpanId": "396fc994ef72ad1f", "TraceId": "1407c7a5ddfdfea819f87ebbc6f96d80", "ParentId": "0000000000000000" },
    { "RequestId": "0HNQST6MCENB1:00000001", "RequestPath": "/accounts" },
    { "CorrelationId": "demo-002", "TraceId": "1407c7a5ddfdfea819f87ebbc6f96d80" }
  ]
}
```

To follow one request end to end, filter the logs on `CorrelationId` (or `TraceId`).

### What is logged

Messages are written at two levels.

**1. Every request**, written automatically by `LoggingBehavior`:
```
Starting DepositCommand
Completed DepositCommand successfully in 97 ms
Completed TransferCommand with error Account.InsufficientFunds (Validation): The account balance is too low for this transfer. in 3 ms
```

**2. Business messages** from each handler, before and after the work:
```
Depositing 1000.00 to account 01a28873-…
Deposited 1000.00 EUR to account 01a28873-…: fee 1.00 (0.10 %), credited 999.00, balance 0.00 -> 999.00
Transferring 500.00 from account 01a28873-… to account 01a28873-…
Transfer 01a28873-… completed: 500.00 EUR from … (balance 499.00) to …, fee 0.50, credited 499.50 (balance 499.50)
Saved 4 row(s) to the primary database
```

Customer names are never logged. Only IDs, IBANs and amounts are.

---

## Running the app

In-memory (no database needed):

```powershell
dotnet run --project src/Banking.Accounts.Api
```

Against LocalDB (primary and replica point to the same database locally):

```powershell
$env:Database__Provider = "SqlServer"
$env:ConnectionStrings__Primary = "Server=(localdb)\MSSQLLocalDB;Database=Banking;Trusted_Connection=True;TrustServerCertificate=True"
$env:ConnectionStrings__Replica = $env:ConnectionStrings__Primary
dotnet run --project src/Banking.Accounts.Api
```

Then call `http://localhost:5180`, e.g. `POST /accounts`.

---

## Tests

```powershell
dotnet test Banking.slnx
```

There is one test project per layer, with 74 tests in total:

| Project | Covers |
|---|---|
| Domain.Tests | Deposit fee (1000 → 999), fee rounding, invalid amounts, transfer fee on the receiver, insufficient funds, same account, `Result` |
| Application.Tests | Handlers (with fake repositories), validators, `ValidationBehavior`, `LoggingBehavior` |
| Infrastructure.Tests | Generic repositories, read side without tracking, DB provider switch, primary/replica connection strings, fee seeding, IBAN generator validity |
| Api.Tests | Full HTTP flow for every endpoint: 201/200/400/404 and the ProblemDetails format, plus the exception handler, the correlation id header and CorrelationId/TraceId on every log line |

---

## IBAN generation

`LocalNlIbanGenerator` builds IBANs in the same format as randomiban.dev/nl:
- `NL` + 2 check digits (ISO 13616 mod-97) + 4-letter bank code (`ABNA`, `INGB`, `RABO`, …) + 10-digit account number
- The account number passes the Dutch *elfproef* (11-test).
- If a generated IBAN already exists, it retries up to 5 times. After that it returns 409.

Example: `NL91ABNA0417164300`. To use the randomiban.dev API instead, add an `IIbanGenerator` implementation
that calls the API, with its key stored in Key Vault, and register it in place of the local one.

---

## Not built yet

- Calling the **randomiban.dev API** (needs an API key); the local generator is used for now.
- **Admin endpoint for changing fee rates**: the `FeeSettings` table is ready.
- **Transaction history** endpoint, e.g. `GET /accounts/{id}/transactions`.
- **Multi-currency**: EUR only for now.
- Authentication / authorization.
