using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace CBS.API;

internal static class ControllerIdentityExtensions
{
    public static string ActorId(this ControllerBase controller) =>
        controller.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated request is missing a user identifier.");
}
