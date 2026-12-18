using Banking.Accounts.Api.Infrastructure;
using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Api.Tests.Infrastructure;

public class ErrorMappingTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Failure, 500)]
    public void ToHttp_MapsErrorTypeToStatusCode(ErrorType type, int expectedStatus)
    {
        Assert.Equal(expectedStatus, ErrorMapping.ToHttp(type).StatusCode);
    }
}
