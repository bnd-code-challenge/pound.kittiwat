using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Domain.Accounts;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.Application.Accounts.GetAccount;

public sealed record GetAccountQuery(Guid AccountId) : IRequest<Result<AccountResponse>>;

internal sealed class GetAccountQueryHandler(
    IReadRepository<Account> accounts,
    ILogger<GetAccountQueryHandler> logger) : IRequestHandler<GetAccountQuery, Result<AccountResponse>>
{
    public async Task<Result<AccountResponse>> Handle(GetAccountQuery request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Reading account {AccountId} from the replica", request.AccountId);

        var account = await accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId, cancellationToken, a => a.Customer);
        if (account is null)
        {
            logger.LogInformation("Account {AccountId} was not found", request.AccountId);
            return AccountErrors.NotFound(request.AccountId);
        }

        logger.LogInformation("Found account {AccountId}", account.Id);

        return new AccountResponse(
            account.Id, account.CustomerId, account.Customer.FirstName, account.Customer.LastName,
            account.Iban, account.Currency, account.Balance, account.CreatedAtUtc);
    }
}
