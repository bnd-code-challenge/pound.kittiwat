using Banking.Accounts.Api.Infrastructure;
using Banking.Accounts.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Banking.Accounts.Api.Tests.Infrastructure;

public class ResultExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Failure, 500)]
    public void ToProblem_MapsErrorTypeToStatusCode(ErrorType type, int expectedStatus)
    {
        var result = Result.Failure(new Error("Test.Code", "Test description.", type));

        var problem = Assert.IsType<ProblemHttpResult>(result.ToProblem());

        Assert.Equal(expectedStatus, problem.StatusCode);
        Assert.Equal("Test description.", problem.ProblemDetails.Detail);
        Assert.Equal("Test.Code", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void ToProblem_ValidationError_IncludesFieldErrors()
    {
        var errors = new Dictionary<string, string[]> { ["Amount"] = ["Must be greater than 0."] };
        var result = Result.Failure(new ValidationError(errors));

        var problem = Assert.IsType<ProblemHttpResult>(result.ToProblem());

        Assert.Equal(400, problem.StatusCode);
        Assert.Same(errors, problem.ProblemDetails.Extensions["errors"]);
    }

    [Fact]
    public void ToProblem_SuccessfulResult_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Result.Success().ToProblem());
    }
}
