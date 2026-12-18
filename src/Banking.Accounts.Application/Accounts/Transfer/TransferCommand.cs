using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Application.Common;
using Banking.Accounts.Domain.Accounts;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Accounts.Transfer;

public sealed record TransferCommand(Guid FromAccountId, Guid ToAccountId, decimal Amount) : IRequest<Result<TransferResponse>>;

internal sealed class TransferCommandValidator : AbstractValidator<TransferCommand>
{
    public TransferCommandValidator()
    {
        RuleFor(x => x.FromAccountId).NotEmpty();
        RuleFor(x => x.ToAccountId).NotEmpty().NotEqual(x => x.FromAccountId)
            .WithMessage("Cannot transfer to the same account.");
        RuleFor(x => x.Amount).ValidAmount();
    }
}

internal sealed class TransferCommandHandler(
    IRepository<Account> accounts,
    IRepository<Transaction> transactions,
    IRepository<FeeSetting> feeSettings,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<TransferCommandHandler> logger) : IRequestHandler<TransferCommand, Result<TransferResponse>>
{
    public async Task<Result<TransferResponse>> Handle(TransferCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Transferring {Amount:0.00} from account {FromAccountId} to account {ToAccountId}",
            request.Amount, request.FromAccountId, request.ToAccountId);

        var from = await accounts.GetByIdAsync(request.FromAccountId, cancellationToken);
        if (from is null)
        {
            logger.LogInformation("Transfer rejected: source account {AccountId} was not found", request.FromAccountId);
            return AccountErrors.NotFound(request.FromAccountId);
        }

        var to = await accounts.GetByIdAsync(request.ToAccountId, cancellationToken);
        if (to is null)
        {
            logger.LogInformation("Transfer rejected: destination account {AccountId} was not found", request.ToAccountId);
            return AccountErrors.NotFound(request.ToAccountId);
        }

        var feeSetting = await feeSettings.GetByIdAsync(FeeTypes.Transfer, cancellationToken);
        if (feeSetting is null)
        {
            logger.LogError("Transfer rejected: no {FeeType} fee is configured in FeeSettings", FeeTypes.Transfer);
            return FeeErrors.NotConfigured(FeeTypes.Transfer);
        }

        var transfer = from.TransferTo(to, request.Amount, feeSetting.Rate, timeProvider.GetUtcNow().UtcDateTime);
        if (transfer.IsFailure)
        {
            logger.LogInformation("Transfer from account {FromAccountId} rejected: {ErrorCode} (balance {Balance:0.00}, requested {Amount:0.00})",
                from.Id, transfer.Error.Code, from.Balance, request.Amount);
            return transfer.Error;
        }

        var (transferId, outgoing, incoming) = transfer.Value;
        transactions.Add(outgoing);
        transactions.Add(incoming);

        // Both balances and both ledger rows are saved in one database transaction.
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        logger.LogInformation(
            "Transfer {TransferId} completed: {Amount:0.00} {Currency} from {FromAccountId} (balance {FromBalance:0.00}) to {ToAccountId}, fee {Fee:0.00}, credited {NetAmount:0.00} (balance {ToBalance:0.00})",
            transferId, incoming.Amount, from.Currency, from.Id, outgoing.BalanceAfter, to.Id, incoming.Fee, incoming.NetAmount, incoming.BalanceAfter);

        return new TransferResponse(
            transferId, from.Id, to.Id, incoming.Amount, incoming.Fee, incoming.NetAmount,
            outgoing.BalanceAfter, outgoing.CreatedAtUtc);
    }
}
