using System.ComponentModel.DataAnnotations;
using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/audit-logs")]
[Authorize(Policy = BankingPolicies.AuditRead)]
public sealed class AuditLogsController(IBankingService bankingService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AuditLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> Search(
        [FromQuery, StringLength(128)] string? actorId,
        [FromQuery, StringLength(80)] string? action,
        [FromQuery, StringLength(80)] string? targetType,
        [FromQuery] Guid? targetId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? until,
        [FromQuery, Range(1, 500)] int limit = 100,
        CancellationToken cancellationToken = default) =>
        Ok(await bankingService.SearchAuditLogsAsync(
            new AuditLogQuery(actorId, action, targetType, targetId, from, until, limit),
            cancellationToken));
}
