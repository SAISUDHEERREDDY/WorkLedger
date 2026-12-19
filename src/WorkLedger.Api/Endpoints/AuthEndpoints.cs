using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkLedger.Api.Contracts;
using WorkLedger.Api.Data;
using WorkLedger.Api.Models;
using WorkLedger.Api.Security;

namespace WorkLedger.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication").AddEndpointFilter<ValidationFilter>();

        group.MapPost("/register", async (RegisterRequest request, WorkLedgerDbContext db,
            JwtTokenService tokens, CancellationToken ct) =>
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(x => x.Email == email, ct))
                return Results.Conflict(new { message = "An account with this email already exists." });

            var (hash, salt) = PasswordHasher.Hash(request.Password);
            var user = new UserAccount
            {
                DisplayName = request.DisplayName.Trim(), Email = email,
                PasswordHash = hash, PasswordSalt = salt
            };
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            return Results.Created("/api/auth/me", tokens.Create(user));
        });

        group.MapPost("/login", async (LoginRequest request, WorkLedgerDbContext db,
            JwtTokenService tokens, CancellationToken ct) =>
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email, ct);
            if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
                return Results.Unauthorized();
            return Results.Ok(tokens.Create(user));
        });

        app.MapGet("/api/auth/me", (ClaimsPrincipal user) => Results.Ok(new
        {
            userId = user.GetUserId(),
            displayName = user.Identity?.Name,
            email = user.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                ?? user.FindFirst("email")?.Value
        })).RequireAuthorization().WithTags("Authentication");

        return app;
    }
}
