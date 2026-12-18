using CBS.Application.Banking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Policy = BankingPolicies.ReportingRead)]
public sealed class ReportsController(IBankingService bankingService) : ControllerBase
{
    [HttpGet("trial-balance")]
    [ProducesResponseType<TrialBalanceReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TrialBalanceReportDto>> TrialBalance(
        [FromQuery] DateOnly? asOf,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.GetTrialBalanceAsync(
            asOf ?? DateOnly.FromDateTime(DateTime.UtcNow),
            cancellationToken));

    [HttpGet("daily-transactions")]
    [ProducesResponseType<DailyTransactionReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DailyTransactionReportDto>> DailyTransactions(
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken) =>
        Ok(await bankingService.GetDailyTransactionReportAsync(
            date ?? DateOnly.FromDateTime(DateTime.UtcNow),
            cancellationToken));
}
