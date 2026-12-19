using System.ComponentModel.DataAnnotations;

namespace WorkLedger.Api.Contracts;

public sealed record CreateClientRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [StringLength(160)] string? CompanyName,
    [Phone, StringLength(30)] string? Phone,
    [StringLength(1000)] string? Notes);

public sealed record UpdateClientRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [StringLength(160)] string? CompanyName,
    [Phone, StringLength(30)] string? Phone,
    [StringLength(1000)] string? Notes);

public sealed record ClientResponse(
    Guid Id,
    string Name,
    string Email,
    string? CompanyName,
    string? Phone,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
