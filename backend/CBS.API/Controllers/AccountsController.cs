using System.ComponentModel.DataAnnotations;
using CBS.API;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/accounts")]
public sealed class AccountsController(IBankingService bankingService) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = BankingPolicies.AccountWrite)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AccountDto>> Open(
        OpenAccountBody body,
        CancellationToken cancellationToken)
    {
        var account = await bankingService.OpenAccountAsync(
            new OpenAccountRequest(body.CustomerId, body.CurrencyCode),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = account.Id }, account);
    }

    [HttpGet]
    [Authorize(Policy = BankingPolicies.AccountRead)]
    [ProducesResponseType<IReadOnlyList<AccountDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AccountDto>>> List(CancellationToken cancellationToken) =>
        Ok(await bankingService.GetAccountsAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = BankingPolicies.AccountRead)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await bankingService.GetAccountAsync(id, cancellationToken));

    [HttpPost("{id:guid}/freeze")]
    [Authorize(Policy = BankingPolicies.AccountStatusChange)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDto>> Freeze(Guid id, CancellationToken cancellationToken) =>
        Ok(await bankingService.FreezeAccountAsync(id, this.ActorId(), HttpContext.TraceIdentifier, cancellationToken));

    [HttpPost("{id:guid}/unfreeze")]
    [Authorize(Policy = BankingPolicies.AccountStatusChange)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDto>> Unfreeze(Guid id, CancellationToken cancellationToken) =>
        Ok(await bankingService.UnfreezeAccountAsync(id, this.ActorId(), HttpContext.TraceIdentifier, cancellationToken));

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = BankingPolicies.AccountStatusChange)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDto>> Close(Guid id, CancellationToken cancellationToken) =>
        Ok(await bankingService.CloseAccountAsync(id, this.ActorId(), HttpContext.TraceIdentifier, cancellationToken));

    [HttpGet("{id:guid}/statement")]
    [Authorize(Policy = BankingPolicies.AccountRead)]
    [ProducesResponseType<IReadOnlyList<StatementLineDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StatementLineDto>>> Statement(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.GetStatementAsync(id, cancellationToken));

    public sealed record OpenAccountBody(
        [Required] Guid CustomerId,
        [Required, StringLength(3, MinimumLength = 3), RegularExpression("^[A-Za-z]{3}$")]
        string CurrencyCode);
}
