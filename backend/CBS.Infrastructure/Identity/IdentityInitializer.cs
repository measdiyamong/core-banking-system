using CBS.Application.Banking;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CBS.Infrastructure.Identity;

public static class IdentityInitializer
{
    private static readonly string[] RoleNames =
    [
        StaffRoles.SystemAdministrator,
        StaffRoles.Teller,
        StaffRoles.CustomerServiceOfficer,
        StaffRoles.BranchManager,
        StaffRoles.Accountant,
        StaffRoles.Auditor
    ];

    public static async Task InitializeAsync(
        IServiceProvider serviceProvider,
        string? email,
        string? password,
        CancellationToken cancellationToken = default)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var roleName in RoleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                EnsureSucceeded(result);
            }
        }

        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Set both BootstrapAdmin:Email and BootstrapAdmin:Password, or leave both unset.");
        }

        var userManager = serviceProvider.GetRequiredService<UserManager<StaffUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new StaffUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);
            EnsureSucceeded(result);
        }

        if (!await userManager.IsInRoleAsync(user, StaffRoles.SystemAdministrator))
        {
            var result = await userManager.AddToRoleAsync(user, StaffRoles.SystemAdministrator);
            EnsureSucceeded(result);
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity initialization failed: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
