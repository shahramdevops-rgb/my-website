using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using PersonalSite.Application.Common.Results;

namespace PersonalSite.Api.Infrastructure;

/// <summary>
/// Turns an Application <see cref="Error"/> into a ProblemDetails response carrying its <c>code</c>. An error that
/// names fields becomes a validation problem: the same body plus <c>errors: { field: [fieldCode, …] }</c>.
/// </summary>
public static class ErrorResults
{
    public static ProblemHttpResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        var status = error.Kind switch
        {
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.TooLarge => StatusCodes.Status413PayloadTooLarge,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = error.Fields is { } fields
            ? new HttpValidationProblemDetails(fields.ToDictionary())
            : new ProblemDetails();
        problem.Status = status;
        problem.Title = error.Message;
        problem.Extensions[ErrorCodes.Member] = error.Code;

        return TypedResults.Problem(problem);
    }
}
