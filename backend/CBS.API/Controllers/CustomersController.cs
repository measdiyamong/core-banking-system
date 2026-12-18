using System.ComponentModel.DataAnnotations;
using CBS.API;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/customers")]
public sealed class CustomersController(IBankingService bankingService) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = BankingPolicies.CustomerWrite)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerDto>> Register(
        RegisterCustomerBody body,
        CancellationToken cancellationToken)
    {
        var customer = await bankingService.RegisterCustomerAsync(
            new RegisterCustomerRequest(body.FullName, body.Email, body.PhoneNumber),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
    }

    [HttpGet]
    [Authorize(Policy = BankingPolicies.CustomerRead)]
    [ProducesResponseType<IReadOnlyList<CustomerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> Search(
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.SearchCustomersAsync(search, cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = BankingPolicies.CustomerRead)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await bankingService.GetCustomerAsync(id, cancellationToken));

    public sealed record RegisterCustomerBody(
        [Required, StringLength(200, MinimumLength = 2)] string FullName,
        [Required, EmailAddress, StringLength(320)] string Email,
        [Required, StringLength(40, MinimumLength = 3)] string PhoneNumber);
}
