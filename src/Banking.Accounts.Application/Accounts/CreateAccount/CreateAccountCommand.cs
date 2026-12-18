using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Accounts.CreateAccount;

/// <summary>Creates a new customer and a new EUR account with a generated IBAN.</summary>
public sealed record CreateAccountCommand(string FirstName, string LastName) : IRequest<Result<AccountResponse>>;

internal sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
    }
}

internal sealed class CreateAccountCommandHandler(
    IIbanGenerator ibanGenerator,
    IRepository<Customer> customers,
    IRepository<Account> accounts,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CreateAccountCommandHandler> logger) : IRequestHandler<CreateAccountCommand, Result<AccountResponse>>
{
    internal const int MaxIbanAttempts = 5;

    public async Task<Result<AccountResponse>> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Generating a unique IBAN for a new account");
        string? iban = null;
        for (var attempt = 1; attempt <= MaxIbanAttempts && iban is null; attempt++)
        {
            var candidate = ibanGenerator.Generate();
            if (await accounts.ExistsAsync(a => a.Iban == candidate, cancellationToken))
            {
                logger.LogWarning("Generated IBAN {Iban} already exists (attempt {Attempt}/{MaxAttempts})", candidate, attempt, MaxIbanAttempts);
                continue;
            }

            iban = candidate;
        }

        if (iban is null)
        {
            return Error.Conflict("Account.IbanUnavailable", "Could not generate a unique IBAN. Please retry.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var customer = Customer.Create(request.FirstName, request.LastName, now);
        var account = Account.Open(customer.Id, iban, now);

        logger.LogInformation("Creating customer {CustomerId} with {Currency} account {AccountId} and IBAN {Iban}",
            customer.Id, account.Currency, account.Id, account.Iban);

        customers.Add(customer);
        accounts.Add(account);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        logger.LogInformation("Created account {AccountId} with IBAN {Iban} for customer {CustomerId}", account.Id, account.Iban, customer.Id);

        return new AccountResponse(
            account.Id, customer.Id, customer.FirstName, customer.LastName,
            account.Iban, account.Currency, account.Balance, account.CreatedAtUtc);
    }
}
