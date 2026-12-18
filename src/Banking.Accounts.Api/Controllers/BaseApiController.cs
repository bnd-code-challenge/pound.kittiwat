using Banking.Accounts.Api.Infrastructure;
using Banking.Accounts.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Accounts.Api.Controllers;

/// <summary>
/// Base for all API controllers: gives access to MediatR and turns a failed <see cref="Result"/>
/// into an RFC 7807 ProblemDetails response (with code, traceId and field errors).
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    private ISender? _sender;

    protected ISender Sender => _sender ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    /// <summary>Success → 200 OK with the value. Failure → ProblemDetails.</summary>
    protected IActionResult HandleResult<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result);

    protected ObjectResult Problem(Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to a problem.");
        }

        var error = result.Error;
        var (statusCode, title, type) = ErrorMapping.ToHttp(error.Type);

        var problem = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext, statusCode: statusCode, title: title, type: type, detail: error.Description);
        problem.Extensions["code"] = error.Code;
        if (error is ValidationError validationError)
        {
            problem.Extensions["errors"] = validationError.Errors;
        }

        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" },
        };
    }
}
