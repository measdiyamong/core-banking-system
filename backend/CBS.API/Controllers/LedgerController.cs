using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/ledger/journals")]
public sealed class LedgerController(IBankingService bankingService) : ControllerBase
{
    [HttpGet("{transactionId:guid}")]
    [Authorize(Policy = BankingPolicies.LedgerRead)]
    [ProducesResponseType<JournalEntryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<JournalEntryDto>> Get(
        Guid transactionId,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.GetJournalEntryAsync(transactionId, cancellationToken));
}
