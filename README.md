# WorkLedger

WorkLedger is a project and invoice management SaaS portfolio project for independent professionals and small teams. It brings clients, delivery work, tasks and billing into one workspace.

## Stack

- .NET 9 Minimal API, C# and EF Core 9
- SQL Server (LocalDB for local development)
- Angular standalone application, TypeScript and SCSS
- JWT bearer authentication
- xUnit API integration tests with SQLite
- Swagger / OpenAPI

## Repository layout

```text
src/WorkLedger.Api/       API, data model, endpoints and EF Core migrations
tests/WorkLedger.Api.Tests/ xUnit API integration tests
frontend/                 Angular workspace dashboard
docs/                     Architecture and development notes
```

## Prerequisites

- .NET 9 SDK
- SQL Server LocalDB or another SQL Server instance
- Node.js 24 LTS and npm
- Git

The API's default connection string targets `(localdb)\\MSSQLLocalDB`. Install the LocalDB feature with an administrator account, then confirm it is available with `sqllocaldb info MSSQLLocalDB`. Set `ConnectionStrings__DefaultConnection` to use another SQL Server instance.

## Database setup

WorkLedger does not create or mutate the schema automatically during application startup. Apply the checked-in EF Core migrations from the repository root:

```powershell
dotnet tool restore
dotnet ef database update --project src/WorkLedger.Api --startup-project src/WorkLedger.Api
```

The repository keeps a local EF tool manifest. Restore it once with `dotnet tool restore`.

## Run the API

```powershell
dotnet restore
dotnet run --project src/WorkLedger.Api
```

The launch profile uses Development, serves HTTP at `http://localhost:5187`, HTTPS at `https://localhost:7246`, and exposes Swagger at `/swagger`. The health route is `GET /health`.

In Development, the API creates an ephemeral JWT signing key at startup when `Jwt:SigningKey` is not set. Tokens stop validating when the API restarts. For deployments, set a unique high-entropy secret through `Jwt__SigningKey` (at least 32 UTF-8 bytes); production startup fails if the key is missing. Never commit production secrets.

## Run the Angular dashboard

```powershell
cd frontend
npm install
npm start
```

The dev server uses `http://localhost:4200` and proxies `/api` requests to the API on port 5187. Create an account from the sign-in page, or sign in with an existing account. The dashboard reads live clients, projects, tasks and invoices from the API.

## Run builds and tests

```powershell
dotnet build WorkLedger.sln
dotnet test WorkLedger.sln
```

```powershell
cd frontend
npm run build
npm test
```

The API integration tests use an isolated in-memory SQLite connection so they do not require LocalDB. The application database and its SQL Server migration still need LocalDB or a configured SQL Server to test end to end.

## API routes

| Area | Routes |
| --- | --- |
| Auth | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me` |
| Clients | `GET/POST /api/clients`, `GET/PUT/DELETE /api/clients/{id}` |
| Projects | `GET/POST /api/projects`, `GET/PUT/DELETE /api/projects/{id}` |
| Tasks | `GET/POST /api/projects/{projectId}/tasks`, `GET/PUT/DELETE /api/tasks/{id}` |
| Invoices | `GET/POST /api/invoices`, `GET/DELETE /api/invoices/{id}`, `PUT /api/invoices/{id}/status` |

All workspace routes require a bearer token. Client and descendant resource queries are scoped to the authenticated account. Invoice totals are calculated from validated line items and rounded to two decimal places. Only draft invoices can be deleted; status changes follow the workflow described in [the architecture notes](docs/architecture.md).

## Current milestone

- [x] API foundation and client CRUD
- [x] EF Core initial migration
- [x] Request validation and API integration tests
- [x] Projects, tasks and invoice API modules
- [x] JWT account registration, sign-in and per-account data scoping
- [x] Angular dashboard, workspace views and sign-in screen
- [ ] Apply the SQL Server migration on a machine with LocalDB / SQL Server
- [ ] Finish create/edit forms and production deployment configuration
