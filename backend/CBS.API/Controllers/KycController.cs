using System.ComponentModel.DataAnnotations;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
public sealed class KycController(IBankingService bankingService) : ControllerBase
{
    [HttpPost("api/v1/customers/{customerId:guid}/kyc-documents")]
    [Authorize(Policy = BankingPolicies.CustomerWrite)]
    [ProducesResponseType<KycDocumentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<KycDocumentDto>> AddDocument(
        Guid customerId,
        KycDocumentBody body,
        CancellationToken cancellationToken)
    {
        var document = await bankingService.AddKycDocumentAsync(
            customerId,
            new CreateKycDocumentRequest(
                body.DocumentType,
                body.ReferenceCode,
                body.IssuedOn,
                body.ExpiresOn),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);
        return CreatedAtAction(nameof(GetDocument), new { documentId = document.Id }, document);
    }

    [HttpGet("api/v1/kyc-documents/{documentId:guid}")]
    [Authorize(Policy = BankingPolicies.CustomerRead)]
    [ProducesResponseType<KycDocumentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<KycDocumentDto>> GetDocument(
        Guid documentId,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.GetKycDocumentAsync(documentId, cancellationToken));

    [HttpGet("api/v1/customers/{customerId:guid}/kyc-documents")]
    [Authorize(Policy = BankingPolicies.CustomerRead)]
    [ProducesResponseType<IReadOnlyList<KycDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KycDocumentDto>>> List(
        Guid customerId,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.GetKycDocumentsAsync(customerId, cancellationToken));

    [HttpPost("api/v1/kyc-documents/{documentId:guid}/review")]
    [Authorize(Policy = BankingPolicies.KycReview)]
    [ProducesResponseType<KycDocumentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<KycDocumentDto>> Review(
        Guid documentId,
        ReviewKycDocumentBody body,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.ReviewKycDocumentAsync(
            documentId,
            body.Verified,
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken));

    public sealed record KycDocumentBody(
        [Required, StringLength(40, MinimumLength = 1)] string DocumentType,
        [Required, StringLength(64, MinimumLength = 1), RegularExpression("^[A-Za-z0-9-]+$")]
        string ReferenceCode,
        DateOnly? IssuedOn,
        DateOnly? ExpiresOn);

    public sealed record ReviewKycDocumentBody(bool Verified);
}
