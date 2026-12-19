using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkLedger.Api.Contracts;
using WorkLedger.Api.Data;
using WorkLedger.Api.Models;
using WorkLedger.Api.Security;

namespace WorkLedger.Api.Endpoints;

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects").WithTags("Projects").RequireAuthorization()
            .AddEndpointFilter<ValidationFilter>();

        group.MapGet("/", async (Guid? clientId, ProjectStatus? status, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var ownerId = user.GetUserId();
            var query = db.Projects.AsNoTracking().Where(x => x.Client.OwnerUserId == ownerId).AsQueryable();
            if (clientId.HasValue) query = query.Where(x => x.ClientId == clientId.Value);
            if (status.HasValue) query = query.Where(x => x.Status == status.Value);
            var projects = await query.OrderBy(x => x.Name).ToListAsync(ct);
            return Results.Ok(projects.Select(ToResponse));
        });

        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var project = await db.Projects.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.Client.OwnerUserId == user.GetUserId(), ct);
            return project is null ? Results.NotFound() : Results.Ok(ToResponse(project));
        });

        group.MapPost("/", async (CreateProjectRequest request, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            if (!await db.Clients.AnyAsync(x => x.Id == request.ClientId && x.OwnerUserId == user.GetUserId(), ct))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["ClientId"] = ["Client does not exist."] });
            var project = new Project
            {
                ClientId = request.ClientId, Name = request.Name.Trim(), Description = Clean(request.Description),
                Status = request.Status, StartDate = request.StartDate, DueDate = request.DueDate
            };
            db.Projects.Add(project);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/projects/{project.Id}", ToResponse(project));
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateProjectRequest request, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var project = await db.Projects.FirstOrDefaultAsync(x => x.Id == id && x.Client.OwnerUserId == user.GetUserId(), ct);
            if (project is null) return Results.NotFound();
            project.Name = request.Name.Trim(); project.Description = Clean(request.Description);
            project.Status = request.Status; project.StartDate = request.StartDate; project.DueDate = request.DueDate;
            project.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(project));
        });

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var project = await db.Projects.FirstOrDefaultAsync(x => x.Id == id && x.Client.OwnerUserId == user.GetUserId(), ct);
            if (project is null) return Results.NotFound();
            db.Projects.Remove(project);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        return app;
    }

    private static ProjectResponse ToResponse(Project x) => new(x.Id, x.ClientId, x.Name, x.Description,
        x.Status, x.StartDate, x.DueDate, x.CreatedAtUtc, x.UpdatedAtUtc);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
