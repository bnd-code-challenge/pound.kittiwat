using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Api.Infrastructure;

/// <summary>Maps an <see cref="ErrorType"/> to its HTTP status code, title and RFC 9110 type link.</summary>
public static class ErrorMapping
{
    public static (int StatusCode, string Title, string Type) ToHttp(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => (StatusCodes.Status400BadRequest, "Bad Request", "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
        ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found", "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
        ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict", "https://tools.ietf.org/html/rfc9110#section-15.5.10"),
        _ => (StatusCodes.Status500InternalServerError, "Server failure", "https://tools.ietf.org/html/rfc9110#section-15.6.1"),
    };
}
