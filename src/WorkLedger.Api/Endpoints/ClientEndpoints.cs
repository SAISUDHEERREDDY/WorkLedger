using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkLedger.Api.Contracts;
using WorkLedger.Api.Data;
using WorkLedger.Api.Models;
using WorkLedger.Api.Security;

namespace WorkLedger.Api.Endpoints;

public static class ClientEndpoints
{
    public static IEndpointRouteBuilder MapClientEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/clients").WithTags("Clients").RequireAuthorization()
            .AddEndpointFilter<ValidationFilter>();

        group.MapGet("/", async (ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var clients = await db.Clients
                .AsNoTracking()
                .Where(x => x.OwnerUserId == user.GetUserId())
                .OrderBy(x => x.Name)
                .Select(x => ToResponse(x))
                .ToListAsync(ct);

            return Results.Ok(clients);
        });

        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var client = await db.Clients.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == user.GetUserId(), ct);

            return client is null ? Results.NotFound() : Results.Ok(ToResponse(client));
        });

        group.MapPost("/", async (CreateClientRequest request, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var ownerId = user.GetUserId();
            var emailExists = await db.Clients.AnyAsync(x => x.OwnerUserId == ownerId && x.Email == email, ct);

            if (emailExists)
                return Results.Conflict(new { message = "A client with this email already exists." });

            var client = new Client
            {
                OwnerUserId = ownerId,
                Name = request.Name.Trim(),
                Email = email,
                CompanyName = Clean(request.CompanyName),
                Phone = Clean(request.Phone),
                Notes = Clean(request.Notes)
            };

            db.Clients.Add(client);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/clients/{client.Id}", ToResponse(client));
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateClientRequest request, ClaimsPrincipal user,
            WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var ownerId = user.GetUserId();
            var client = await db.Clients.FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, ct);
            if (client is null) return Results.NotFound();

            var email = request.Email.Trim().ToLowerInvariant();
            var emailUsedByAnotherClient = await db.Clients
                .AnyAsync(x => x.Id != id && x.OwnerUserId == ownerId && x.Email == email, ct);

            if (emailUsedByAnotherClient)
                return Results.Conflict(new { message = "Another client already uses this email." });

            client.Name = request.Name.Trim();
            client.Email = email;
            client.CompanyName = Clean(request.CompanyName);
            client.Phone = Clean(request.Phone);
            client.Notes = Clean(request.Notes);
            client.UpdatedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(client));
        });

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var client = await db.Clients.FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == user.GetUserId(), ct);
            if (client is null) return Results.NotFound();

            db.Clients.Remove(client);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        return app;
    }

    private static ClientResponse ToResponse(Client client) => new(
        client.Id, client.Name, client.Email, client.CompanyName,
        client.Phone, client.Notes, client.CreatedAtUtc, client.UpdatedAtUtc);

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
