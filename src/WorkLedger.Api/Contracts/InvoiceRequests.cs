using System.ComponentModel.DataAnnotations;
using WorkLedger.Api.Models;

namespace WorkLedger.Api.Contracts;

public sealed record InvoiceLineRequest(
    [Required, StringLength(240, MinimumLength = 1)] string Description,
    [Range(typeof(decimal), "0.01", "1000000000")] decimal Quantity,
    [Range(typeof(decimal), "0", "1000000000")] decimal UnitPrice);

public sealed record CreateInvoiceRequest(
    [Required] Guid ClientId,
    [Required, StringLength(32, MinimumLength = 1)] string InvoiceNumber,
    DateOnly IssueDate,
    DateOnly DueDate,
    [StringLength(2000)] string? Notes,
    [Required, MinLength(1), MaxLength(50)] IReadOnlyList<InvoiceLineRequest> Lines) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines is null)
            yield break;

        if (IssueDate == default)
            yield return new ValidationResult("Issue date is required.", [nameof(IssueDate)]);
        if (DueDate == default)
            yield return new ValidationResult("Due date is required.", [nameof(DueDate)]);
        if (DueDate < IssueDate)
            yield return new ValidationResult("Due date must be on or after issue date.", [nameof(DueDate)]);

        for (var index = 0; index < Lines.Count; index++)
        {
            var errors = new List<ValidationResult>();
            Validator.TryValidateObject(Lines[index], new ValidationContext(Lines[index]), errors, validateAllProperties: true);
            foreach (var error in errors)
                yield return new ValidationResult(error.ErrorMessage, [$"Lines[{index}].{error.MemberNames.FirstOrDefault()}"]);
        }
    }
}

public sealed record InvoiceResponse(Guid Id, Guid ClientId, string InvoiceNumber,
    DateOnly IssueDate, DateOnly DueDate, InvoiceStatus Status, string? Notes,
    IReadOnlyList<InvoiceLineResponse> Lines, decimal Total, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);

public sealed record InvoiceLineResponse(Guid Id, string Description, decimal Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record UpdateInvoiceStatusRequest([EnumDataType(typeof(InvoiceStatus))] InvoiceStatus Status);
