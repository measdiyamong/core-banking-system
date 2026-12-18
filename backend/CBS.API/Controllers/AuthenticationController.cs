using System.ComponentModel.DataAnnotations;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthenticationController(IStaffAuthenticationService authenticationService) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    [ProducesResponseType<StaffLoginResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffLoginResponse>> Login(
        LoginBody body,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Ok(await authenticationService.LoginAsync(new StaffLoginRequest(body.Email, body.Password)));
    }

    public sealed record LoginBody(
        [Required, EmailAddress, StringLength(320)] string Email,
        [Required, StringLength(256, MinimumLength = 1)] string Password);
}
