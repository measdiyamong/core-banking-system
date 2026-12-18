using System.ComponentModel.DataAnnotations;
using CBS.API;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/transactions")]
public sealed class TransactionsController(IBankingService bankingService) : ControllerBase
{
    [HttpPost("deposits")]
    [Authorize(Policy = BankingPolicies.TransactionPosting)]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionDto>> Deposit(
        DepositBody body,
        [FromHeader(Name = "Idempotency-Key"), Required, StringLength(128, MinimumLength = 1)]
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await bankingService.DepositAsync(
            new PostDepositRequest(
                body.AccountId, body.Amount, body.CurrencyCode, idempotencyKey, body.Description),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);
        return Created($"/api/v1/transactions/{result.Id}", result);
    }

    [HttpPost("withdrawals")]
    [Authorize(Policy = BankingPolicies.TransactionPosting)]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionDto>> Withdraw(
        WithdrawalBody body,
        [FromHeader(Name = "Idempotency-Key"), Required, StringLength(128, MinimumLength = 1)]
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await bankingService.WithdrawAsync(
            new PostWithdrawalRequest(
                body.AccountId, body.Amount, body.CurrencyCode, idempotencyKey, body.Description),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);
        return Created($"/api/v1/transactions/{result.Id}", result);
    }

    [HttpPost("transfers")]
    [Authorize(Policy = BankingPolicies.TransactionPosting)]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionDto>> Transfer(
        TransferBody body,
        [FromHeader(Name = "Idempotency-Key"), Required, StringLength(128, MinimumLength = 1)]
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await bankingService.TransferAsync(
            new PostTransferRequest(
                body.SourceAccountId,
                body.DestinationAccountId,
                body.Amount,
                body.CurrencyCode,
                idempotencyKey,
                body.Description),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);
        return Created($"/api/v1/transactions/{result.Id}", result);
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = BankingPolicies.TransactionReversal)]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionDto>> Reverse(
        Guid id,
        ReverseBody body,
        [FromHeader(Name = "Idempotency-Key"), Required, StringLength(128, MinimumLength = 1)]
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await bankingService.ReverseTransactionAsync(
            id,
            idempotencyKey,
            body.Reason,
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);
        return Created($"/api/v1/transactions/{result.Id}", result);
    }

    [HttpGet]
    [Authorize(Policy = BankingPolicies.TransactionRead)]
    [ProducesResponseType<IReadOnlyList<TransactionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> List(CancellationToken cancellationToken) =>
        Ok(await bankingService.GetTransactionsAsync(cancellationToken));

    public sealed record DepositBody(
        [Required] Guid AccountId,
        [Range(typeof(decimal), "0.0001", "999999999999999")]
        decimal Amount,
        [Required, StringLength(3, MinimumLength = 3), RegularExpression("^[A-Za-z]{3}$")]
        string CurrencyCode,
        [StringLength(500)]
        string? Description);

    public sealed record WithdrawalBody(
        [Required] Guid AccountId,
        [Range(typeof(decimal), "0.0001", "999999999999999")]
        decimal Amount,
        [Required, StringLength(3, MinimumLength = 3), RegularExpression("^[A-Za-z]{3}$")]
        string CurrencyCode,
        [StringLength(500)]
        string? Description);

    public sealed record TransferBody(
        [Required] Guid SourceAccountId,
        [Required] Guid DestinationAccountId,
        [Range(typeof(decimal), "0.0001", "999999999999999")]
        decimal Amount,
        [Required, StringLength(3, MinimumLength = 3), RegularExpression("^[A-Za-z]{3}$")]
        string CurrencyCode,
        [StringLength(500)]
        string? Description);

    public sealed record ReverseBody(
        [Required, StringLength(500, MinimumLength = 1)]
        string Reason);
}
