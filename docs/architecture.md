# Architecture notes

## Initial architecture
The first milestone uses ASP.NET Core Minimal APIs with a small endpoint module and EF Core DbContext. This keeps the first vertical slice easy to understand while leaving room to split into Application, Domain and Infrastructure projects as business rules grow.

## Initial data model
`Client` is the first aggregate candidate. Email is normalized to lowercase and uniquely indexed. Timestamps are stored in UTC.

## Next design decisions
- Replace `EnsureCreated` with EF Core migrations before shared environments.
- Add pagination and filtering to client listing.
- Introduce service/application layer when project and invoice workflows are added.
- Add authentication before exposing customer data publicly.
- Add integration tests against a disposable SQL Server database.
