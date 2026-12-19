using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkLedger.Api.Contracts;
using WorkLedger.Api.Data;
using WorkLedger.Api.Models;
using WorkLedger.Api.Security;

namespace WorkLedger.Api.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var projectTasks = app.MapGroup("/api/projects/{projectId:guid}/tasks")
            .WithTags("Tasks").RequireAuthorization().AddEndpointFilter<ValidationFilter>();

        projectTasks.MapGet("/", async (Guid projectId, WorkTaskStatus? status, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var query = db.Tasks.AsNoTracking()
                .Where(x => x.ProjectId == projectId && x.Project.Client.OwnerUserId == user.GetUserId());
            if (status.HasValue) query = query.Where(x => x.Status == status.Value);
            var items = await query.OrderBy(x => x.DueDate).ThenBy(x => x.Title).ToListAsync(ct);
            return Results.Ok(items.Select(ToResponse));
        });

        projectTasks.MapPost("/", async (Guid projectId, CreateTaskRequest request, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            if (!await db.Projects.AnyAsync(x => x.Id == projectId && x.Client.OwnerUserId == user.GetUserId(), ct))
                return Results.NotFound("Project not found.");
            var task = new WorkTask
            {
                ProjectId = projectId, Title = request.Title.Trim(), Description = Clean(request.Description),
                Status = request.Status, DueDate = request.DueDate
            };
            db.Tasks.Add(task);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/projects/{projectId}/tasks/{task.Id}", ToResponse(task));
        });

        var tasks = app.MapGroup("/api/tasks").WithTags("Tasks").RequireAuthorization()
            .AddEndpointFilter<ValidationFilter>();
        tasks.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var task = await db.Tasks.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.Project.Client.OwnerUserId == user.GetUserId(), ct);
            return task is null ? Results.NotFound() : Results.Ok(ToResponse(task));
        });
        tasks.MapPut("/{id:guid}", async (Guid id, UpdateTaskRequest request, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var task = await db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.Project.Client.OwnerUserId == user.GetUserId(), ct);
            if (task is null) return Results.NotFound();
            task.Title = request.Title.Trim(); task.Description = Clean(request.Description);
            task.Status = request.Status; task.DueDate = request.DueDate; task.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(task));
        });
        tasks.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, WorkLedgerDbContext db, CancellationToken ct) =>
        {
            var task = await db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.Project.Client.OwnerUserId == user.GetUserId(), ct);
            if (task is null) return Results.NotFound();
            db.Tasks.Remove(task); await db.SaveChangesAsync(ct); return Results.NoContent();
        });
        return app;
    }

    private static TaskResponse ToResponse(WorkTask x) => new(x.Id, x.ProjectId, x.Title, x.Description,
        x.Status, x.DueDate, x.CreatedAtUtc, x.UpdatedAtUtc);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
