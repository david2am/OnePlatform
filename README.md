# OnePlatform

OnePlatform is an educational .NET project exploring payment clearing and settlement between participating credit unions. It is an early-stage prototype and does not process real payments or move funds.

## Repository structure

```text
onePlatform.slnx                    Solution file
onePlatform.csproj                  ASP.NET Core API — entry point
onePlatform.AppHost/                 .NET Aspire orchestration project
  AppHost.cs                         Local infrastructure and service definitions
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
      Shared/                       Cross-cutting abstractions, value objects,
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

Persistence is SQL Server via Entity Framework Core. The `ClearingDbContext` holds the Clearing aggregates and is configured through EF Core Fluent API in each aggregate's `Infrastructure/Persistence/SqlServer/` folder.

### Local infrastructure with .NET Aspire

The solution uses **.NET Aspire** to orchestrate the local development environment.

The AppHost defines the SQL Server resource and the Clearing database. Aspire manages the SQL Server container, connection-string injection, service startup, and dependency ordering.

The API receives its database connection string through Aspire's service configuration (`ConnectionStrings:Clearing`). This keeps infrastructure configuration out of the Clearing module.

SQL Server uses a persistent Docker volume, so database data survives container restarts.

In Development, the API automatically applies pending EF Core migrations during startup, before the application begins serving requests and background services start processing.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [.NET Aspire CLI](https://learn.microsoft.com/en-us/dotnet/aspire/cli/overview) (for running the AppHost)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [`sqlcmd`](https://learn.microsoft.com/en-us/sql/tools/sqlcmd/sqlcmd-utility) (required for database cleanup commands)
- [`just`](https://github.com/casey/just) task runner (optional but recommended)

## Run locally

1. Start Docker Desktop.
2. Configure the Aspire `sql-password` secret parameter if it has not been configured yet.
3. Start the Aspire application:

```bash
just run
```

Aspire starts SQL Server and the API. The API connects to the `Clearing` database, creates it if necessary, and applies pending migrations automatically.

The API is served at `http://localhost:5221`. In Development, the OpenAPI document is available at [http://localhost:5221/openapi/v1.json](http://localhost:5221/openapi/v1.json).

The Aspire dashboard provides visibility into the running resources, service logs, and resource health. Its URL is printed when the AppHost starts.

## Database management

The local SQL Server instance and the Clearing database are managed by Aspire.

A persistent Docker volume is used for SQL Server data. Restarting the application does not delete the database.

EF Core migrations define the database schema. Pending migrations are applied automatically when the API starts in Development.

**Important:** `db-clean` deletes application data while preserving the database structure and EF Core migration history. It does not drop and recreate the database.

## Common tasks

| Command | Description |
|---|---|
| `just run` | Start the Aspire application (SQL Server and API) |
| `just watch` | Start the application with hot reload |
| `just build` | Build the solution |
| `just test` | Run all tests |
| `just migration <name>` | Add a new EF Core migration |
| `just migration-remove` | Remove the last unapplied migration |
| `just db-clean` | Delete application data while preserving schema and migration history |
| `just db-reset` | Reset application data; preserves schema and migration history |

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
      "Role": "DebtorAgent"
    },
    {
      "InstitutionId": "01A1F9A4-8E7D-77D8-9A13-580CC6B90E0F",
      "Role": "CreditorAgent"
    }
  ],
  "InitiatedAt": "2026-10-30T14:00:00Z"
}
```

The `.http` files in the repository root contain additional sample requests that can be run directly with the VS Code REST Client extension.