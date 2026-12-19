# Architecture notes

## Application shape

The API remains a small ASP.NET Core Minimal API with endpoint modules, contracts, EF Core models and a DbContext. This keeps the current vertical slices easy to follow. A separate Application/Domain/Infrastructure split can be introduced when workflows and business rules warrant the extra projects.

The Angular client is a standalone application. The dashboard reads the REST API through an `HttpClient` service; a development proxy forwards `/api` to the API port. The access token is held in `sessionStorage` for the browser session and attached by a functional HTTP interceptor.

## Authentication and data ownership

- Registration and login use normalized lowercase email addresses.
- Passwords are salted and hashed with PBKDF2-HMAC-SHA256; plaintext passwords are never persisted.
- JWT bearer tokens expire after the configured lifetime. Development uses a process-local random key unless configured; deployments must provide `Jwt__SigningKey` from a secret store.
- API workspace routes require authentication. Each client has an owner user ID, and projects, tasks, invoices and nested invoice lines are queried through that owner relationship.
- Client email uniqueness is per account. Invoice numbers are unique across the database for now.

## Persistence model

`Client` is the main ownership boundary. A client can have projects, invoices and an account owner. Projects have tasks. Invoices contain immutable line snapshots with a quantity and unit price so later edits to project work do not alter issued invoice amounts. Invoice totals are calculated from line items; they are not stored as a second source of truth.

EF Core migrations are checked into `src/WorkLedger.Api/Data/Migrations`. The API deliberately does not create or migrate databases at startup. Apply migrations with `dotnet ef database update` before using data routes. `EnsureCreated` is limited to the isolated SQLite test fixture and is not used by the application.

## Validation and workflow rules

- HTTP request contracts use DataAnnotations and an endpoint filter to return consistent 400 validation problems.
- Emails are trimmed and normalized; text fields are trimmed before persistence.
- Invoice lines require a nonblank description, positive quantity and nonnegative unit price. Due dates cannot precede issue dates, and database check constraints repeat quantity/price invariants.
- Invoice statuses move from Draft to Sent or Void, from Sent to Paid, Overdue or Void, and from Overdue to Paid or Void. Only drafts can be deleted.

## Tests

The xUnit integration suite starts the real API pipeline and replaces SQL Server with a shared in-memory SQLite database. It covers client validation and CRUD, authentication and owner isolation, project/task creation, invoice totals and status transitions. This makes routine CI independent of a local SQL Server install. Applying the SQL Server migration against LocalDB remains an environment-specific verification step.

## Follow-up

- Add create/edit forms for the Angular list views.
- Add pagination, sorting and filtering to API list routes as workspace data grows.
- Add refresh-token rotation or a managed identity provider before production use.
- Add rate limiting and account recovery flows before public deployment.
- Add CI, deployment configuration and a production database plan.
