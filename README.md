# WorkLedger

An original project and invoice management SaaS portfolio project.

## Technology
- ASP.NET Core Web API (.NET 9)
- Entity Framework Core 9
- SQL Server
- Angular frontend (next milestone)
- xUnit (next milestone)

## Current milestone
Backend foundation + client CRUD API.

## Prerequisites
- .NET 9 SDK
- SQL Server (LocalDB, Developer, or Docker)
- Git

## Run the API
1. Update the connection string in `src/WorkLedger.Api/appsettings.json`.
2. From the repository root:

```bash
dotnet restore
dotnet run --project src/WorkLedger.Api
```

Swagger is enabled in Development. The API uses `EnsureCreated` temporarily for the first local run; we'll replace this with EF Core migrations in the next database milestone.

## First API endpoints
- `GET /api/clients`
- `GET /api/clients/{id}`
- `POST /api/clients`
- `PUT /api/clients/{id}`
- `DELETE /api/clients/{id}`
- `GET /health`

## Roadmap
- [x] Solution and API foundation
- [x] Client CRUD endpoints and validation
- [ ] EF Core migrations and database seeding
- [ ] Angular application and client screens
- [ ] Authentication and authorization
- [ ] Projects and task management
- [ ] Invoice generation
- [ ] Dashboard, tests, CI/CD and deployment

## Portfolio note
This repository is intended to contain original implementation work. Do not copy code from tutorial repositories. Add screenshots, architecture decisions, tests and deployment details as they are completed.
