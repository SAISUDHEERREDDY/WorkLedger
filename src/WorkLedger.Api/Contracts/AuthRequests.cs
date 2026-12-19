using System.ComponentModel.DataAnnotations;

namespace WorkLedger.Api.Contracts;

public sealed record RegisterRequest(
    [Required, StringLength(120, MinimumLength = 2)] string DisplayName,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, MinLength(12), MaxLength(128)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, MinLength(1), MaxLength(128)] string Password);

public sealed record AccessTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc,
    Guid UserId, string DisplayName, string Email);
