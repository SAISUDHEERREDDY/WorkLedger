using System.ComponentModel.DataAnnotations;

namespace WorkLedger.Api.Endpoints;

public sealed class ValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        foreach (var argument in context.Arguments)
        {
            if (argument is null || argument is string || argument.GetType().IsPrimitive)
                continue;

            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(argument, new ValidationContext(argument), results, validateAllProperties: true))
            {
                var errors = results
                    .SelectMany(result => result.MemberNames.DefaultIfEmpty(string.Empty),
                        (result, member) => new { Member = member, Error = result.ErrorMessage ?? "The value is invalid." })
                    .GroupBy(x => x.Member)
                    .ToDictionary(group => group.Key, group => group.Select(x => x.Error).ToArray());

                return Results.ValidationProblem(errors);
            }

            if (argument is WorkLedger.Api.Contracts.CreateClientRequest or WorkLedger.Api.Contracts.UpdateClientRequest)
            {
                var name = (string?)argument.GetType().GetProperty("Name")?.GetValue(argument);
                if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 2)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = ["Name must contain at least 2 non-whitespace characters."] });
            }
        }

        return await next(context);
    }
}
