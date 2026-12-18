using CBS.API;
using CBS.Application.Banking;
using CBS.Infrastructure.Banking;
using CBS.Infrastructure.Identity;
using CBS.Infrastructure.Persistence;
using CBS.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument();
builder.Services.AddCors(options => options.AddPolicy("AngularClient", policy =>
    policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddIdentityCore<StaffUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<Microsoft.AspNetCore.Identity.IdentityRole<Guid>>()
    .AddSignInManager()
    .AddEntityFrameworkStores<BankingDbContext>();

var signingKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Configure Jwt:SigningKey using secure environment-specific secret storage.");
    }

    signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}

if (Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
}

var jwtSettings = new JwtSettings(
    builder.Configuration["Jwt:Issuer"] ?? "CoreBankingSystem",
    builder.Configuration["Jwt:Audience"] ?? "CoreBankingSystem.Client",
    signingKey,
    TimeSpan.FromMinutes(15));
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy(BankingPolicies.CustomerRead, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.Teller, StaffRoles.CustomerServiceOfficer,
            StaffRoles.BranchManager, StaffRoles.Accountant, StaffRoles.Auditor));
    options.AddPolicy(BankingPolicies.CustomerWrite, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.Teller, StaffRoles.CustomerServiceOfficer));
    options.AddPolicy(BankingPolicies.AccountRead, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.Teller, StaffRoles.CustomerServiceOfficer,
            StaffRoles.BranchManager, StaffRoles.Accountant, StaffRoles.Auditor));
    options.AddPolicy(BankingPolicies.AccountWrite, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.Teller));
    options.AddPolicy(BankingPolicies.AccountStatusChange, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.BranchManager));
    options.AddPolicy(BankingPolicies.TransactionPosting, policy =>
        policy.RequireRole(StaffRoles.Teller));
    options.AddPolicy(BankingPolicies.TransactionReversal, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.BranchManager));
    options.AddPolicy(BankingPolicies.TransactionRead, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.Teller, StaffRoles.BranchManager,
            StaffRoles.Accountant, StaffRoles.Auditor));
    options.AddPolicy(BankingPolicies.KycReview, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.BranchManager));
    options.AddPolicy(BankingPolicies.LedgerRead, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.BranchManager,
            StaffRoles.Accountant, StaffRoles.Auditor));
    options.AddPolicy(BankingPolicies.ReportingRead, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.BranchManager,
            StaffRoles.Accountant, StaffRoles.Auditor));
    options.AddPolicy(BankingPolicies.AuditRead, policy =>
        policy.RequireRole(StaffRoles.SystemAdministrator, StaffRoles.Auditor));
});

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

var connectionString = builder.Configuration.GetConnectionString("BankingDatabase")
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:BankingDatabase using environment-specific configuration.");

builder.Services.AddDbContext<BankingDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IBankingService, BankingService>();
builder.Services.AddScoped<IStaffAuthenticationService, StaffAuthenticationService>();
builder.Services.AddScoped<IStaffManagementService, StaffManagementService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseCors("AngularClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BankingDbContext>();
    await BankingDatabaseInitializer.InitializeAsync(dbContext);
    await IdentityInitializer.InitializeAsync(
        scope.ServiceProvider,
        app.Configuration["BootstrapAdmin:Email"],
        app.Configuration["BootstrapAdmin:Password"]);
}

app.Run();

public partial class Program;
