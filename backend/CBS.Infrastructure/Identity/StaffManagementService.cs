using CBS.Application.Banking;
using CBS.Domain.Banking;
using CBS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CBS.Infrastructure.Identity;

public sealed class StaffManagementService(
    BankingDbContext dbContext,
    UserManager<StaffUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager) : IStaffManagementService
{
    private static readonly HashSet<string> AllowedRoles =
    [
        StaffRoles.SystemAdministrator,
        StaffRoles.Teller,
        StaffRoles.CustomerServiceOfficer,
        StaffRoles.BranchManager,
        StaffRoles.Accountant,
        StaffRoles.Auditor
    ];

    public async Task<StaffUserDto> CreateAsync(
        CreateStaffUserRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var role = request.Role.Trim();
        if (!AllowedRoles.Contains(role) || !await roleManager.RoleExistsAsync(role))
        {
            throw new BankingRuleException("The selected staff role is not supported.");
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new BankingConflictException("A staff user with this email already exists.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var user = new StaffUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new StaffManagementException(string.Join("; ", createResult.Errors.Select(error => error.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new StaffManagementException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }

        dbContext.AuditRecords.Add(AuditRecord.Create(
            actorId,
            "StaffUserCreated",
            "StaffUser",
            user.Id,
            correlationId,
            DateTimeOffset.UtcNow));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var roles = await userManager.GetRolesAsync(user);
        return new StaffUserDto(user.Id, email, roles.ToArray());
    }
}
