using Banking.Accounts.Application.Behaviors;
using Banking.Accounts.Domain.Common;
using FluentValidation;
using MediatR;

namespace Banking.Accounts.Application.Tests.Behaviors;

public class ValidationBehaviorTests
{
    public sealed record TestCommand(decimal Amount) : IRequest<Result<int>>;

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator() => RuleFor(x => x.Amount).GreaterThan(0);
    }

    [Fact]
    public async Task InvalidRequest_ReturnsValidationError_AndSkipsHandler()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<int>>([new TestCommandValidator()]);
        var handlerCalled = false;

        var result = await behavior.Handle(new TestCommand(0), _ =>
        {
            handlerCalled = true;
            return Task.FromResult(Result.Success(1));
        }, CancellationToken.None);

        Assert.False(handlerCalled);
        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Contains(nameof(TestCommand.Amount), error.Errors.Keys);
    }

    [Fact]
    public async Task ValidRequest_CallsHandler()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<int>>([new TestCommandValidator()]);

        var result = await behavior.Handle(new TestCommand(10), _ => Task.FromResult(Result.Success(1)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value);
    }
}
