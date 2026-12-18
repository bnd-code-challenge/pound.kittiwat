using Banking.Accounts.Application.Accounts;
using Banking.Accounts.Application.Accounts.CreateAccount;
using Banking.Accounts.Application.Accounts.Deposit;
using Banking.Accounts.Application.Accounts.GetAccount;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Accounts.Api.Controllers;

public sealed record CreateAccountRequest(string FirstName, string LastName);

public sealed record DepositRequest(decimal Amount);

[Route("accounts")]
public sealed class AccountsController : BaseApiController
{
    /// <summary>Creates a new customer and EUR account with a generated NL IBAN.</summary>
    [HttpPost]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new CreateAccountCommand(request.FirstName, request.LastName), cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { accountId = result.Value.Id }, result.Value)
            : Problem(result);
    }

    /// <summary>Gets an account and its balance (read from the replica).</summary>
    [HttpGet("{accountId:guid}")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid accountId, CancellationToken cancellationToken) =>
        HandleResult(await Sender.Send(new GetAccountQuery(accountId), cancellationToken));

    /// <summary>Deposits money. The deposit fee is deducted (1000 at 0.1% → 999 credited).</summary>
    [HttpPost("{accountId:guid}/deposits")]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deposit(Guid accountId, DepositRequest request, CancellationToken cancellationToken) =>
        HandleResult(await Sender.Send(new DepositCommand(accountId, request.Amount), cancellationToken));
}
