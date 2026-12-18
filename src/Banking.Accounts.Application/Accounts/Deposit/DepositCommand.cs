using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Application.Common;
using Banking.Accounts.Domain.Accounts;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Accounts.Deposit;

public sealed record DepositCommand(Guid AccountId, decimal Amount) : IRequest<Result<TransactionResponse>>;

internal sealed class DepositCommandValidator : AbstractValidator<DepositCommand>
{
    public DepositCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Amount).ValidAmount();
    }
}

internal sealed class DepositCommandHandler(
    IRepository<Account> accounts,
    IRepository<Transaction> transactions,
    IRepository<FeeSetting> feeSettings,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<DepositCommandHandler> logger) : IRequestHandler<DepositCommand, Result<TransactionResponse>>
{
    public async Task<Result<TransactionResponse>> Handle(DepositCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Depositing {Amount:0.00} to account {AccountId}", request.Amount, request.AccountId);

        var account = await accounts.GetByIdAsync(request.AccountId, cancellationToken);
        if (account is null)
        {
            logger.LogInformation("Deposit rejected: account {AccountId} was not found", request.AccountId);
            return AccountErrors.NotFound(request.AccountId);
        }

        var feeSetting = await feeSettings.GetByIdAsync(FeeTypes.Deposit, cancellationToken);
        if (feeSetting is null)
        {
            logger.LogError("Deposit rejected: no {FeeType} fee is configured in FeeSettings", FeeTypes.Deposit);
            return FeeErrors.NotConfigured(FeeTypes.Deposit);
        }

        var balanceBefore = account.Balance;
        var deposit = account.Deposit(request.Amount, feeSetting.Rate, timeProvider.GetUtcNow().UtcDateTime);
        if (deposit.IsFailure)
        {
            logger.LogInformation("Deposit to account {AccountId} rejected: {ErrorCode}", account.Id, deposit.Error.Code);
            return deposit.Error;
        }

        var tx = deposit.Value;
        transactions.Add(tx);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        logger.LogInformation(
            "Deposited {Amount:0.00} {Currency} to account {AccountId}: fee {Fee:0.00} ({FeeRate:P2}), credited {NetAmount:0.00}, balance {BalanceBefore:0.00} -> {BalanceAfter:0.00}",
            tx.Amount, account.Currency, account.Id, tx.Fee, feeSetting.Rate, tx.NetAmount, balanceBefore, tx.BalanceAfter);

        return TransactionResponse.From(tx);
    }
}
