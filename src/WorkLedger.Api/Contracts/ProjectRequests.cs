using System.ComponentModel.DataAnnotations;
using WorkLedger.Api.Models;

namespace WorkLedger.Api.Contracts;

public sealed record CreateProjectRequest(
    [Required, StringLength(160, MinimumLength = 2)] string Name,
    [Required] Guid ClientId,
    [StringLength(2000)] string? Description,
    [EnumDataType(typeof(ProjectStatus))] ProjectStatus Status = ProjectStatus.Planned,
    DateOnly? StartDate = null,
    DateOnly? DueDate = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && DueDate.HasValue && DueDate.Value < StartDate.Value)
            yield return new ValidationResult("Due date must be on or after the start date.", [nameof(DueDate)]);
    }
}

public sealed record UpdateProjectRequest(
    [Required, StringLength(160, MinimumLength = 2)] string Name,
    [StringLength(2000)] string? Description,
    [EnumDataType(typeof(ProjectStatus))] ProjectStatus Status,
    DateOnly? StartDate,
    DateOnly? DueDate) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && DueDate.HasValue && DueDate.Value < StartDate.Value)
            yield return new ValidationResult("Due date must be on or after the start date.", [nameof(DueDate)]);
    }
}

public sealed record ProjectResponse(Guid Id, Guid ClientId, string Name, string? Description,
    ProjectStatus Status, DateOnly? StartDate, DateOnly? DueDate, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);
