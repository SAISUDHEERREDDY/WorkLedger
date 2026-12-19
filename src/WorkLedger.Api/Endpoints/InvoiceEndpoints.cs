using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkLedger.Api.Contracts;
using WorkLedger.Api.Data;
using WorkLedger.Api.Models;
using WorkLedger.Api.Security;

namespace WorkLedger.Api.Endpoints;

public static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/invoices").WithTags("Invoices").RequireAuthorization()
            .AddEndpointFilter<ValidationFilter>();

        group.MapGet("/", async (Guid? clientId, InvoiceStatus? status, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var query = db.Invoices.AsNoTracking().Include(x => x.Lines)
                .Where(x => x.Client.OwnerUserId == user.GetUserId()).AsQueryable();
            if (clientId.HasValue) query = query.Where(x => x.ClientId == clientId.Value);
            if (status.HasValue) query = query.Where(x => x.Status == status.Value);
            var invoices = await query.OrderByDescending(x => x.IssueDate).ToListAsync(ct);
            return Results.Ok(invoices.Select(ToResponse));
        });

        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var invoice = await db.Invoices.AsNoTracking().Include(x => x.Lines)
                .FirstOrDefaultAsync(x => x.Id == id && x.Client.OwnerUserId == user.GetUserId(), ct);
            return invoice is null ? Results.NotFound() : Results.Ok(ToResponse(invoice));
        });

        group.MapPost("/", async (CreateInvoiceRequest request, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            if (!await db.Clients.AnyAsync(x => x.Id == request.ClientId && x.OwnerUserId == user.GetUserId(), ct))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["ClientId"] = ["Client does not exist."] });
            var number = request.InvoiceNumber.Trim();
            if (await db.Invoices.AnyAsync(x => x.InvoiceNumber == number, ct))
                return Results.Conflict(new { message = "An invoice with this number already exists." });

            var invoice = new Invoice
            {
                ClientId = request.ClientId, InvoiceNumber = number, IssueDate = request.IssueDate,
                DueDate = request.DueDate, Notes = Clean(request.Notes), Status = InvoiceStatus.Draft,
                Lines = request.Lines.Select(line => new InvoiceLine
                {
                    Description = line.Description.Trim(), Quantity = line.Quantity, UnitPrice = line.UnitPrice
                }).ToList()
            };
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/invoices/{invoice.Id}", ToResponse(invoice));
        });

        group.MapPut("/{id:guid}/status", async (Guid id, UpdateInvoiceStatusRequest request,
            ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var invoice = await db.Invoices.Include(x => x.Lines)
                .FirstOrDefaultAsync(x => x.Id == id && x.Client.OwnerUserId == user.GetUserId(), ct);
            if (invoice is null) return Results.NotFound();
            if (!CanTransition(invoice.Status, request.Status))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["Status"] = [$"Invoice status cannot change from {invoice.Status} to {request.Status}."]
                });
            invoice.Status = request.Status;
            invoice.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(invoice));
        });

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var invoice = await db.Invoices.FirstOrDefaultAsync(x => x.Id == id && x.Client.OwnerUserId == user.GetUserId(), ct);
            if (invoice is null) return Results.NotFound();
            if (invoice.Status != InvoiceStatus.Draft)
                return Results.Conflict(new { message = "Only draft invoices can be deleted." });
            db.Invoices.Remove(invoice);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        return app;
    }

    private static bool CanTransition(InvoiceStatus current, InvoiceStatus next) => current switch
    {
        InvoiceStatus.Draft => next is InvoiceStatus.Sent or InvoiceStatus.Void,
        InvoiceStatus.Sent => next is InvoiceStatus.Paid or InvoiceStatus.Overdue or InvoiceStatus.Void,
        InvoiceStatus.Overdue => next is InvoiceStatus.Paid or InvoiceStatus.Void,
        _ => false
    };

    private static InvoiceResponse ToResponse(Invoice invoice)
    {
        var lines = invoice.Lines.OrderBy(x => x.Id).Select(x => new InvoiceLineResponse(
            x.Id, x.Description, x.Quantity, x.UnitPrice, decimal.Round(x.Quantity * x.UnitPrice, 2, MidpointRounding.AwayFromZero))).ToArray();
        return new(invoice.Id, invoice.ClientId, invoice.InvoiceNumber, invoice.IssueDate, invoice.DueDate,
            invoice.Status, invoice.Notes, lines, lines.Sum(x => x.LineTotal), invoice.CreatedAtUtc, invoice.UpdatedAtUtc);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
