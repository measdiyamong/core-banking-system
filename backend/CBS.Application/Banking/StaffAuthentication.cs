namespace CBS.Application.Banking;

public sealed record StaffLoginRequest(string Email, string Password);
public sealed record StaffLoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt, IReadOnlyList<string> Roles);
public sealed record CreateStaffUserRequest(string Email, string Password, string Role);
public sealed record StaffUserDto(Guid Id, string Email, IReadOnlyList<string> Roles);

public interface IStaffAuthenticationService
{
    Task<StaffLoginResponse> LoginAsync(StaffLoginRequest request);
}

public interface IStaffManagementService
{
    Task<StaffUserDto> CreateAsync(
        CreateStaffUserRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken);
}

public sealed class InvalidCredentialsException() : Exception("Email or password is incorrect.");

public sealed class StaffManagementException(string message) : Exception(message);

public sealed record JwtSettings(string Issuer, string Audience, string SigningKey, TimeSpan Lifetime);

public static class StaffRoles
{
    public const string SystemAdministrator = "SystemAdministrator";
    public const string Teller = "Teller";
    public const string CustomerServiceOfficer = "CustomerServiceOfficer";
    public const string BranchManager = "BranchManager";
    public const string Accountant = "Accountant";
    public const string Auditor = "Auditor";
}

public static class BankingPolicies
{
    public const string CustomerRead = "CustomerRead";
    public const string CustomerWrite = "CustomerWrite";
    public const string AccountRead = "AccountRead";
    public const string AccountWrite = "AccountWrite";
    public const string AccountStatusChange = "AccountStatusChange";
    public const string TransactionPosting = "TransactionPosting";
    public const string TransactionReversal = "TransactionReversal";
    public const string LedgerRead = "LedgerRead";
    public const string TransactionRead = "TransactionRead";
    public const string KycReview = "KycReview";
    public const string ReportingRead = "ReportingRead";
    public const string AuditRead = "AuditRead";
}
