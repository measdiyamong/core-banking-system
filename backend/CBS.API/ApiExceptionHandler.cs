using CBS.Application.Banking;
using CBS.Domain.Banking;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            BankingRuleException => (StatusCodes.Status400BadRequest, "Business rule rejected", exception.Message),
            StaffManagementException => (StatusCodes.Status400BadRequest, "Staff user was not created", exception.Message),
            ResourceNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", exception.Message),
            BankingConflictException => (StatusCodes.Status409Conflict, "Request conflict", exception.Message),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "Authentication failed", exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected server error", "The request could not be completed.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception processing request {TraceId}", httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path,
                Extensions = { ["traceId"] = httpContext.TraceIdentifier }
            },
            cancellationToken);

        return true;
    }
}
