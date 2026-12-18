namespace CBS.Application.Banking;

public sealed record RegisterCustomerRequest(string FullName, string Email, string PhoneNumber);
public sealed record CreateKycDocumentRequest(
    string DocumentType,
    string ReferenceCode,
    DateOnly? IssuedOn,
    DateOnly? ExpiresOn);
public sealed record OpenAccountRequest(Guid CustomerId, string CurrencyCode);
public sealed record PostDepositRequest(Guid AccountId, decimal Amount, string CurrencyCode, string IdempotencyKey, string? Description);
public sealed record PostWithdrawalRequest(Guid AccountId, decimal Amount, string CurrencyCode, string IdempotencyKey, string? Description);
public sealed record PostTransferRequest(Guid SourceAccountId, Guid DestinationAccountId, decimal Amount, string CurrencyCode, string IdempotencyKey, string? Description);
public sealed record AuditLogQuery(
    string? ActorId,
    string? Action,
    string? TargetType,
    Guid? TargetId,
    DateTimeOffset? From,
    DateTimeOffset? Until,
    int Limit);

public sealed record CustomerDto(
    Guid Id,
    string CustomerNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record AccountDto(
    Guid Id,
    string AccountNumber,
    Guid CustomerId,
    string CurrencyCode,
    string Status,
    decimal Balance,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt);

public sealed record TransactionDto(
    Guid Id,
    string Reference,
    string Type,
    string Status,
    Guid? SourceAccountId,
    Guid? DestinationAccountId,
    decimal Amount,
    string CurrencyCode,
    string Description,
    DateTimeOffset CreatedAt,
    Guid? ReversalOfTransactionId,
    Guid? ReversedByTransactionId);

public sealed record KycDocumentDto(
    Guid Id,
    Guid CustomerId,
    string DocumentType,
    string ReferenceCode,
    DateOnly? IssuedOn,
    DateOnly? ExpiresOn,
    string Status,
    DateTimeOffset RecordedAt,
    DateTimeOffset? ReviewedAt,
    string? ReviewedBy);

public sealed record TrialBalanceLineDto(
    string LedgerAccountCode,
    string LedgerAccountName,
    string AccountClass,
    string CurrencyCode,
    decimal Debits,
    decimal Credits,
    decimal DebitBalance,
    decimal CreditBalance);

public sealed record TrialBalanceReportDto(DateOnly AsOf, IReadOnlyList<TrialBalanceLineDto> Lines);

public sealed record DailyTransactionSummaryDto(
    string Type,
    string CurrencyCode,
    int Count,
    decimal TotalAmount);

public sealed record DailyTransactionReportDto(
    DateOnly Date,
    int TransactionCount,
    IReadOnlyList<DailyTransactionSummaryDto> Breakdown);

public sealed record AuditLogDto(
    Guid Id,
    string ActorId,
    string Action,
    string TargetType,
    Guid TargetId,
    string CorrelationId,
    DateTimeOffset OccurredAt);

public sealed record StatementLineDto(
    string Reference,
    string Type,
    decimal Debit,
    decimal Credit,
    decimal Balance,
    string CurrencyCode,
    string Description,
    DateTimeOffset PostedAt);

public sealed record JournalLineDto(
    string LedgerAccountCode,
    string LedgerAccountName,
    decimal Debit,
    decimal Credit,
    string CurrencyCode);

public sealed record JournalEntryDto(
    Guid Id,
    string TransactionReference,
    DateTimeOffset PostedAt,
    IReadOnlyList<JournalLineDto> Lines);
