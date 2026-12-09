# OnePlatform

OnePlatform is an educational .NET project exploring payment clearing and settlement between participating credit unions. It is an early-stage prototype and does not process real payments or move funds.

## Repository structure

```text
onePlatform.slnx                    Solution file
onePlatform.csproj                  ASP.NET Core API — entry point
src/
  Api/
    Accounts/                       Account API endpoints and request models
    Institutions/                   Institution API endpoints and request models
    Payments/                       Payment API endpoints and request models
  Modules/
    Clearing/
      Accounts/                     Account aggregate (domain, application, infrastructure)
      Institutions/                 Institution aggregate (domain, application, infrastructure)
      Payments/                     Payment aggregate (domain, application, infrastructure)
      Shared/                       Cross-cutting abstractions: base entities, value objects,
                                    Result<T>/Error types, EF Core DbContext, migrations
tests/
  Clearing/
    Accounts/                       Unit tests for the Account aggregate
requestAccounts.http                Sample account requests (VS Code REST Client)
requestInstitutions.http            Sample institution requests
requestPayments.http                Sample payment requests
justfile                            Task runner (see Common tasks below)
```

The Clearing module follows a vertical-slice layout: each aggregate owns its Domain, Application, and Infrastructure layers. The API project references the Clearing module and wires everything together through `DependencyInjection.cs`.

## Architecture

The project uses **CQRS with MediatR**: every write is a `ICommand`/`ICommandHandler` pair and every read is a `IQuery`/`IQueryHandler` pair. Handlers return a `Result<T>` that wraps either a value or an `Error`; controllers map errors to HTTP problem responses (422, 409, 404, or 500).

Persistence is SQL Server via Entity Framework Core. The `ClearingDbContext` holds all three aggregates and is configured through EF Fluent API in each aggregate's `Infrastructure/Persistence/SqlServer/` folder.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for SQL Server)
- [`just`](https://github.com/casey/just) task runner (optional but recommended)

## Run locally

```bash
# 1. Start SQL Server
just db-create        # first time only — creates the Docker container
just db-start         # subsequent runs

# 2. Set the connection string secret
just secrets-init
just secrets-set

# 3. Apply migrations
just db-update

# 4. Start the API
just run
```

The API is served at `http://localhost:5221`. In Development, the OpenAPI document is at [http://localhost:5221/openapi/v1.json](http://localhost:5221/openapi/v1.json).

## Common tasks

| Command | Description |
|---|---|
| `just run` | Start the API |
| `just watch` | Start with hot reload |
| `just build` | Build the solution |
| `just test` | Run all tests |
| `just db-start` / `just db-stop` | Start or stop the SQL Server container |
| `just db-update` | Apply pending EF Core migrations |
| `just migration <name>` | Add a new migration |
| `just migration-remove` | Remove the last unapplied migration |
| `just db-reset` | Drop and recreate the database |
| `just secrets-set` | Store the connection string in user secrets |

Run `just` with no arguments to list all available tasks.

## API endpoints

### Institutions

| Method | Path | Description |
|---|---|---|
| `POST` | `/api/institutions` | Register a new institution |
| `PUT` | `/api/institutions/{id}/membership` | Enroll an institution as a member |
| `GET` | `/api/institutions?routingNumber={rn}` | Look up an institution by routing number |

**Register an institution**
```http
POST http://localhost:5221/api/institutions
Content-Type: application/json

{
  "Name": "CU A",
  "RoutingNumber": "021000021",
  "IsMember": true,
  "MembershipSince": "2020-10-30T14:00:00Z"
}
```

### Accounts

| Method | Path | Description |
|---|---|---|
| `POST` | `/api/accounts` | Open a new account |
| `PUT` | `/api/accounts/{id}/status` | Change account status |
| `GET` | `/api/accounts?institutionId={id}` | List accounts for an institution |

**Open an account**
```http
POST http://localhost:5221/api/accounts
Content-Type: application/json

{
  "InstitutionId": "01A1F9A4-80A6-7172-927F-B841E91C7193",
  "AccountNumber": "123456789",
  "Currency": "USD"
}
```

### Payments

| Method | Path | Description |
|---|---|---|
| `POST` | `/api/payments` | Submit a payment for clearing |
| `GET` | `/api/payments/{id}` | Retrieve a payment by ID |

**Submit a payment**
```http
POST http://localhost:5221/api/payments
Content-Type: application/json

{
  "MessageId": "123",
  "EndToEndId": "321",
  "Amount": 500000,
  "Currency": "USD",
  "DebtorAccountNumber": "123321",
  "DebtorName": "Carlo",
  "DebtorInstitutionId": "01A1F9A4-80A6-7172-927F-B841E91C7193",
  "CreditorAccountNumber": "456654",
  "CreditorName": "Laura",
  "CreditorInstitutionId": "01A1F9A4-8E7D-77D8-9A13-580CC6B90E0F",
  "PaymentAgents": [
    {
      "InstitutionId": "01A1F9A4-80A6-7172-927F-B841E91C7193",
      "AccountId": "01A1F9A6-9AA0-7ADD-A131-AC6030F25B40",
      "Role": "DebtorAgent"
    },
    {
      "InstitutionId": "01A1F9A4-8E7D-77D8-9A13-580CC6B90E0F",
      "AccountId": "01A1F9A6-A88C-729D-AA04-695847AABAB5",
      "Role": "CreditorAgent"
    }
  ],
  "InitiatedAt": "2026-10-30T14:00:00Z"
}
```

The `.http` files in the repository root contain additional sample requests that can be run directly with the VS Code REST Client extension.

