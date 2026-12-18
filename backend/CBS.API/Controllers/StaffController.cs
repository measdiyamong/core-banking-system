using System.ComponentModel.DataAnnotations;
using CBS.API;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/staff/users")]
[Authorize(Roles = StaffRoles.SystemAdministrator)]
public sealed class StaffController(IStaffManagementService staffManagementService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<StaffUserDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StaffUserDto>> Create(
        CreateStaffUserBody body,
        CancellationToken cancellationToken)
    {
        var staffUser = await staffManagementService.CreateAsync(
            new CreateStaffUserRequest(body.Email, body.Password, body.Role),
            this.ActorId(),
            HttpContext.TraceIdentifier,
            cancellationToken);

        return Created($"/api/v1/staff/users/{staffUser.Id}", staffUser);
    }

    public sealed record CreateStaffUserBody(
        [Required, EmailAddress, StringLength(320)] string Email,
        [Required, StringLength(128, MinimumLength = 12)] string Password,
        [Required, StringLength(40)] string Role);
}
