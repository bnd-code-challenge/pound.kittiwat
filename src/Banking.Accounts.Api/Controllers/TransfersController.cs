using Banking.Accounts.Application.Accounts;
using Banking.Accounts.Application.Accounts.Transfer;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Accounts.Api.Controllers;

public sealed record TransferRequest(Guid FromAccountId, Guid ToAccountId, decimal Amount);

[Route("transfers")]
public sealed class TransfersController : BaseApiController
{
    /// <summary>Transfers money between internal accounts. The receiver pays the fee (1000 → 999 received).</summary>
    [HttpPost]
    [ProducesResponseType<TransferResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transfer(TransferRequest request, CancellationToken cancellationToken) =>
        HandleResult(await Sender.Send(new TransferCommand(request.FromAccountId, request.ToAccountId, request.Amount), cancellationToken));
}
