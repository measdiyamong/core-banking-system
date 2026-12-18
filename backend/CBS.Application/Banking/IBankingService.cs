namespace CBS.Application.Banking;

public interface IBankingService
{
    Task<CustomerDto> RegisterCustomerAsync(RegisterCustomerRequest request, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CustomerDto>> SearchCustomersAsync(string? search, CancellationToken cancellationToken);
    Task<CustomerDto> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken);
    Task<KycDocumentDto> AddKycDocumentAsync(Guid customerId, CreateKycDocumentRequest request, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<KycDocumentDto> GetKycDocumentAsync(Guid documentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<KycDocumentDto>> GetKycDocumentsAsync(Guid customerId, CancellationToken cancellationToken);
    Task<KycDocumentDto> ReviewKycDocumentAsync(Guid documentId, bool verified, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<AccountDto> OpenAccountAsync(OpenAccountRequest request, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken);
    Task<AccountDto> GetAccountAsync(Guid accountId, CancellationToken cancellationToken);
    Task<AccountDto> FreezeAccountAsync(Guid accountId, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<AccountDto> UnfreezeAccountAsync(Guid accountId, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<AccountDto> CloseAccountAsync(Guid accountId, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StatementLineDto>> GetStatementAsync(Guid accountId, CancellationToken cancellationToken);
    Task<TransactionDto> DepositAsync(PostDepositRequest request, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<TransactionDto> WithdrawAsync(PostWithdrawalRequest request, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<TransactionDto> TransferAsync(PostTransferRequest request, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<TransactionDto> ReverseTransactionAsync(Guid transactionId, string idempotencyKey, string? reason, string actorId, string correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(CancellationToken cancellationToken);
    Task<JournalEntryDto> GetJournalEntryAsync(Guid transactionId, CancellationToken cancellationToken);
    Task<TrialBalanceReportDto> GetTrialBalanceAsync(DateOnly asOf, CancellationToken cancellationToken);
    Task<DailyTransactionReportDto> GetDailyTransactionReportAsync(DateOnly date, CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditLogDto>> SearchAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken);
}
