using System.ComponentModel.DataAnnotations;
using WorkLedger.Api.Models;

namespace WorkLedger.Api.Contracts;

public sealed record CreateTaskRequest(
    [Required, StringLength(160, MinimumLength = 2)] string Title,
    [StringLength(2000)] string? Description,
    [EnumDataType(typeof(WorkTaskStatus))] WorkTaskStatus Status = WorkTaskStatus.Todo,
    DateOnly? DueDate = null);

public sealed record UpdateTaskRequest(
    [Required, StringLength(160, MinimumLength = 2)] string Title,
    [StringLength(2000)] string? Description,
    [EnumDataType(typeof(WorkTaskStatus))] WorkTaskStatus Status,
    DateOnly? DueDate);

public sealed record TaskResponse(Guid Id, Guid ProjectId, string Title, string? Description,
    WorkTaskStatus Status, DateOnly? DueDate, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);
