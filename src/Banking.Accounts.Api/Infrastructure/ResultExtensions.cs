using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Api.Infrastructure;

/// <summary>
/// Converts a failed <see cref="Result"/> into an RFC 7807 ProblemDetails response.
/// </summary>
public static class ResultExtensions
{
    public static IResult ToProblem(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to a problem.");
        }

        var error = result.Error;
        var (statusCode, type, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "https://tools.ietf.org/html/rfc9110#section-15.5.1", "Bad Request"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "https://tools.ietf.org/html/rfc9110#section-15.5.5", "Not Found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "https://tools.ietf.org/html/rfc9110#section-15.5.10", "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "https://tools.ietf.org/html/rfc9110#section-15.6.1", "Server failure"),
        };

        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error is ValidationError validationError)
        {
            extensions["errors"] = validationError.Errors;
        }

        return Results.Problem(
            statusCode: statusCode,
            type: type,
            title: title,
            detail: error.Description,
            extensions: extensions);
    }
}
