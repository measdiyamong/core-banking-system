using CBS.Application.Banking;
using CBS.Domain.Banking;
using CBS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CBS.Infrastructure.Banking;

public sealed class BankingService(BankingDbContext dbContext) : IBankingService
{
    private const int StatementLimit = 500;

    public async Task<CustomerDto> RegisterCustomerAsync(
        RegisterCustomerRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var customer = Customer.Register(
            $"CIF-{Guid.NewGuid():N}",
            request.FullName,
            request.Email,
            request.PhoneNumber,
            DateTimeOffset.UtcNow);

        dbContext.Customers.Add(customer);
        dbContext.AuditRecords.Add(CreateAudit(actorId, "CustomerRegistered", "Customer", customer.Id, correlationId));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(customer);
    }

    public async Task<IReadOnlyList<CustomerDto>> SearchCustomersAsync(
        string? search,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(customer =>
                EF.Functions.ILike(customer.CustomerNumber, $"%{term}%") ||
                EF.Functions.ILike(customer.FullName, $"%{term}%") ||
                EF.Functions.ILike(customer.Email, $"%{term}%"));
        }

        return await query
            .OrderBy(customer => customer.FullName)
            .Take(100)
            .Select(customer => ToDto(customer))
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerDto> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == customerId, cancellationToken)
            ?? throw new ResourceNotFoundException("Customer was not found.");

        return ToDto(customer);
    }

    public async Task<KycDocumentDto> AddKycDocumentAsync(
        Guid customerId,
        CreateKycDocumentRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var customerExists = await dbContext.Customers.AsNoTracking()
            .AnyAsync(customer => customer.Id == customerId, cancellationToken);
        if (!customerExists)
        {
            throw new ResourceNotFoundException("Customer was not found.");
        }

        var document = CustomerKycDocument.Record(
            customerId,
            request.DocumentType,
            request.ReferenceCode,
            request.IssuedOn,
            request.ExpiresOn,
            DateTimeOffset.UtcNow);
        dbContext.CustomerKycDocuments.Add(document);
        dbContext.AuditRecords.Add(CreateAudit(actorId, "KycDocumentRecorded", "KycDocument", document.Id, correlationId));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(document);
    }

    public async Task<IReadOnlyList<KycDocumentDto>> GetKycDocumentsAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var customerExists = await dbContext.Customers.AsNoTracking()
            .AnyAsync(customer => customer.Id == customerId, cancellationToken);
        if (!customerExists)
        {
            throw new ResourceNotFoundException("Customer was not found.");
        }

        return await dbContext.CustomerKycDocuments.AsNoTracking()
            .Where(document => document.CustomerId == customerId)
            .OrderByDescending(document => document.RecordedAt)
            .Select(document => ToDto(document))
            .ToListAsync(cancellationToken);
    }

    public async Task<KycDocumentDto> GetKycDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.CustomerKycDocuments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken)
            ?? throw new ResourceNotFoundException("KYC document was not found.");

        return ToDto(document);
    }

    public async Task<KycDocumentDto> ReviewKycDocumentAsync(
        Guid documentId,
        bool verified,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var document = await dbContext.CustomerKycDocuments
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken)
            ?? throw new ResourceNotFoundException("KYC document was not found.");

        document.Review(verified, actorId, DateTimeOffset.UtcNow);
        dbContext.AuditRecords.Add(CreateAudit(
            actorId,
            verified ? "KycDocumentVerified" : "KycDocumentRejected",
            "KycDocument",
            document.Id,
            correlationId));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(document);
    }

    public async Task<AccountDto> OpenAccountAsync(
        OpenAccountRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers
            .SingleOrDefaultAsync(item => item.Id == request.CustomerId, cancellationToken)
            ?? throw new ResourceNotFoundException("Customer was not found.");

        if (customer.Status != CustomerStatus.Active)
        {
            throw new BankingRuleException("An account can only be opened for an active customer.");
        }

        var account = BankAccount.Open(
            GenerateAccountNumber(),
            customer.Id,
            request.CurrencyCode,
            DateTimeOffset.UtcNow);

        dbContext.Accounts.Add(account);
        dbContext.AuditRecords.Add(CreateAudit(actorId, "AccountOpened", "Account", account.Id, correlationId));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(account);
    }

    public async Task<AccountDto> GetAccountAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == accountId, cancellationToken)
            ?? throw new ResourceNotFoundException("Account was not found.");

        return ToDto(account);
    }

    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken) =>
        await dbContext.Accounts.AsNoTracking()
            .OrderBy(account => account.AccountNumber)
            .Take(500)
            .Select(account => ToDto(account))
            .ToListAsync(cancellationToken);

    public async Task<AccountDto> FreezeAccountAsync(
        Guid accountId,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts
            .SingleOrDefaultAsync(item => item.Id == accountId, cancellationToken)
            ?? throw new ResourceNotFoundException("Account was not found.");

        account.Freeze();
        dbContext.AuditRecords.Add(CreateAudit(actorId, "AccountFrozen", "Account", account.Id, correlationId));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(account);
    }

    public async Task<AccountDto> UnfreezeAccountAsync(
        Guid accountId,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts
            .SingleOrDefaultAsync(item => item.Id == accountId, cancellationToken)
            ?? throw new ResourceNotFoundException("Account was not found.");

        account.Unfreeze();
        dbContext.AuditRecords.Add(CreateAudit(actorId, "AccountUnfrozen", "Account", account.Id, correlationId));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(account);
    }

    public async Task<AccountDto> CloseAccountAsync(
        Guid accountId,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        await using var dbTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM accounts WHERE \"Id\" = {accountId} FOR UPDATE",
                cancellationToken);

            var account = await dbContext.Accounts
                .SingleOrDefaultAsync(item => item.Id == accountId, cancellationToken)
                ?? throw new ResourceNotFoundException("Account was not found.");

            account.Close(DateTimeOffset.UtcNow);
            dbContext.AuditRecords.Add(CreateAudit(actorId, "AccountClosed", "Account", account.Id, correlationId));
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
            return ToDto(account);
        }
        catch (DbUpdateConcurrencyException)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw new BankingConflictException("Account changed during closure. Retry the request.");
        }
    }

    public async Task<IReadOnlyList<StatementLineDto>> GetStatementAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(account => account.Id == accountId, cancellationToken)
            ?? throw new ResourceNotFoundException("Account was not found.");

        var transactions = await dbContext.Transactions.AsNoTracking()
            .Where(item => item.SourceAccountId == accountId || item.DestinationAccountId == accountId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Take(StatementLimit)
            .ToListAsync(cancellationToken);

        var balance = account.Balance;
        var lines = new List<StatementLineDto>(transactions.Count);
        foreach (var item in transactions)
        {
            var credit = item.DestinationAccountId == accountId;
            var debitAmount = credit ? 0 : item.Amount;
            var creditAmount = credit ? item.Amount : 0;
            lines.Add(new StatementLineDto(
                item.Reference,
                item.Type.ToString(),
                debitAmount,
                creditAmount,
                balance,
                item.CurrencyCode,
                item.Description,
                item.CreatedAt));
            balance += credit ? -item.Amount : item.Amount;
        }

        lines.Reverse();
        return lines;
    }

    public Task<TransactionDto> DepositAsync(
        PostDepositRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken) =>
        PostAsync(
            TransactionType.Deposit,
            null,
            request.AccountId,
            request.Amount,
            request.CurrencyCode,
            request.IdempotencyKey,
            request.Description,
            actorId,
            correlationId,
            cancellationToken);

    public Task<TransactionDto> WithdrawAsync(
        PostWithdrawalRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken) =>
        PostAsync(
            TransactionType.Withdrawal,
            request.AccountId,
            null,
            request.Amount,
            request.CurrencyCode,
            request.IdempotencyKey,
            request.Description,
            actorId,
            correlationId,
            cancellationToken);

    public Task<TransactionDto> TransferAsync(
        PostTransferRequest request,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken) =>
        PostAsync(
            TransactionType.Transfer,
            request.SourceAccountId,
            request.DestinationAccountId,
            request.Amount,
            request.CurrencyCode,
            request.IdempotencyKey,
            request.Description,
            actorId,
            correlationId,
            cancellationToken);

    public async Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(CancellationToken cancellationToken) =>
        await dbContext.Transactions.AsNoTracking()
            .OrderByDescending(item => item.CreatedAt)
            .Take(100)
            .Select(item => ToDto(item))
            .ToListAsync(cancellationToken);

    public async Task<JournalEntryDto> GetJournalEntryAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var transaction = await dbContext.Transactions.AsNoTracking()
            .Include(item => item.JournalEntry)
                .ThenInclude(entry => entry.Lines)
            .SingleOrDefaultAsync(item => item.Id == transactionId, cancellationToken)
            ?? throw new ResourceNotFoundException("Transaction was not found.");

        var journal = transaction.JournalEntry
            ?? throw new ResourceNotFoundException("Journal entry was not found.");

        var accountNames = await dbContext.LedgerAccounts.AsNoTracking()
            .ToDictionaryAsync(account => account.Id, cancellationToken);

        return new JournalEntryDto(
            journal.Id,
            transaction.Reference,
            journal.PostedAt,
            journal.Lines.Select(line =>
            {
                var ledgerAccount = accountNames[line.LedgerAccountId];
                return new JournalLineDto(
                    ledgerAccount.Code,
                    ledgerAccount.Name,
                    line.DebitAmount,
                    line.CreditAmount,
                    line.CurrencyCode);
            }).ToList());
    }

    public async Task<TransactionDto> ReverseTransactionAsync(
        Guid transactionId,
        string idempotencyKey,
        string? reason,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var normalizedKey = idempotencyKey.Trim();
        if (normalizedKey.Length is 0 or > 128)
        {
            throw new BankingRuleException("Idempotency key must contain between 1 and 128 characters.");
        }

        var normalizedReason = reason?.Trim() ?? string.Empty;
        if (normalizedReason.Length is 0 or > 500)
        {
            throw new BankingRuleException("A reversal reason of 1 to 500 characters is required.");
        }

        var existing = await dbContext.Transactions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.IdempotencyKey == normalizedKey, cancellationToken);
        if (existing is not null)
        {
            return ToDto(EnsureSameReversal(existing, transactionId, normalizedReason));
        }

        var originalSnapshot = await dbContext.Transactions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == transactionId, cancellationToken)
            ?? throw new ResourceNotFoundException("Transaction was not found.");
        if (originalSnapshot.Type == TransactionType.Reversal)
        {
            throw new BankingRuleException("A reversal transaction cannot itself be reversed.");
        }

        await using var dbTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var accountIds = new[] { originalSnapshot.SourceAccountId, originalSnapshot.DestinationAccountId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .Order()
            .ToArray();

            foreach (var accountId in accountIds)
            {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM accounts WHERE \"Id\" = {accountId} FOR UPDATE",
                cancellationToken);
            }

            existing = await dbContext.Transactions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ReversalOfTransactionId == transactionId, cancellationToken);
            if (existing is not null)
            {
            throw new BankingConflictException("Transaction has already been reversed.");
            }

            var original = await dbContext.Transactions
            .Include(item => item.JournalEntry)
                .ThenInclude(entry => entry.Lines)
            .SingleAsync(item => item.Id == transactionId, cancellationToken);
            if (original.Status != TransactionStatus.Posted)
            {
            throw new BankingConflictException("Only a posted transaction can be reversed.");
            }

            var accounts = await dbContext.Accounts
            .Where(account => accountIds.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, cancellationToken);
            var reversalSourceId = original.DestinationAccountId;
            var reversalDestinationId = original.SourceAccountId;
            if (reversalSourceId.HasValue)
            {
            accounts[reversalSourceId.Value].ApplyReversal(-original.Amount);
            }

            if (reversalDestinationId.HasValue)
            {
            accounts[reversalDestinationId.Value].ApplyReversal(original.Amount);
            }

            var reversal = BankingTransaction.Create(
            $"TXN-{Guid.NewGuid():N}",
            normalizedKey,
            TransactionType.Reversal,
            reversalSourceId,
            reversalDestinationId,
            original.Amount,
            original.CurrencyCode,
            normalizedReason,
            DateTimeOffset.UtcNow,
            original.Id);
            var originalJournal = original.JournalEntry
            ?? throw new BankingRuleException("Transaction has no journal entry to reverse.");
            var reversalLines = originalJournal.Lines.Select(line =>
            JournalEntryLine.Create(
                line.LedgerAccountId,
                line.CreditAmount,
                line.DebitAmount,
                line.CurrencyCode));
            reversal.AttachJournalEntry(JournalEntry.Create(reversal.Id, reversal.CreatedAt, reversalLines));
            original.MarkReversed(reversal.Id);

            dbContext.Transactions.Add(reversal);
            dbContext.AuditRecords.Add(CreateAudit(
            actorId,
            "TransactionReversed",
            "Transaction",
            original.Id,
            correlationId));
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
            return ToDto(reversal);
        }
        catch (DbUpdateConcurrencyException)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw new BankingConflictException("Account changed during reversal. Retry with the same idempotency key.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
            existing = await dbContext.Transactions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.IdempotencyKey == normalizedKey, cancellationToken);
            if (existing is null)
            {
            throw new BankingConflictException("A conflicting record prevented the reversal from posting.");
            }

            return ToDto(EnsureSameReversal(existing, transactionId, normalizedReason));
        }
    }

    public async Task<TrialBalanceReportDto> GetTrialBalanceAsync(
        DateOnly asOf,
        CancellationToken cancellationToken)
    {
        if (asOf == DateOnly.MaxValue)
        {
            throw new BankingRuleException("Trial balance date is out of range.");
        }

        var endExclusive = new DateTimeOffset(
            asOf.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var totals = await dbContext.JournalEntries.AsNoTracking()
            .Where(entry => entry.PostedAt < endExclusive)
            .SelectMany(entry => entry.Lines)
            .GroupBy(line => new { line.LedgerAccountId, line.CurrencyCode })
            .Select(group => new
            {
                group.Key.LedgerAccountId,
                group.Key.CurrencyCode,
                Debits = group.Sum(line => line.DebitAmount),
                Credits = group.Sum(line => line.CreditAmount)
            })
            .ToListAsync(cancellationToken);

        var ledgerIds = totals.Select(item => item.LedgerAccountId).Distinct().ToArray();
        var ledgerAccounts = await dbContext.LedgerAccounts.AsNoTracking()
            .Where(account => ledgerIds.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, cancellationToken);

        var lines = totals
            .Select(item =>
            {
                var account = ledgerAccounts[item.LedgerAccountId];
                return new TrialBalanceLineDto(
                    account.Code,
                    account.Name,
                    account.AccountClass,
                    item.CurrencyCode,
                    item.Debits,
                    item.Credits,
                    Math.Max(item.Debits - item.Credits, 0m),
                    Math.Max(item.Credits - item.Debits, 0m));
            })
            .OrderBy(item => item.LedgerAccountCode)
            .ThenBy(item => item.CurrencyCode)
            .ToList();

        return new TrialBalanceReportDto(asOf, lines);
    }

    public async Task<DailyTransactionReportDto> GetDailyTransactionReportAsync(
        DateOnly date,
        CancellationToken cancellationToken)
    {
        if (date == DateOnly.MaxValue)
        {
            throw new BankingRuleException("Report date is out of range.");
        }

        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var endExclusive = start.AddDays(1);
        var grouped = await dbContext.Transactions.AsNoTracking()
            .Where(item => item.CreatedAt >= start && item.CreatedAt < endExclusive)
            .GroupBy(item => new { item.Type, item.CurrencyCode })
            .Select(group => new
            {
                group.Key.Type,
                group.Key.CurrencyCode,
                Count = group.Count(),
                TotalAmount = group.Sum(item => item.Amount)
            })
            .ToListAsync(cancellationToken);
        var breakdown = grouped
            .Select(item => new DailyTransactionSummaryDto(
                item.Type.ToString(),
                item.CurrencyCode,
                item.Count,
                item.TotalAmount))
            .OrderBy(item => item.Type)
            .ThenBy(item => item.CurrencyCode)
            .ToList();

        return new DailyTransactionReportDto(date, breakdown.Sum(item => item.Count), breakdown);
    }

    public async Task<IReadOnlyList<AuditLogDto>> SearchAuditLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Limit is < 1 or > 500)
        {
            throw new BankingRuleException("Audit log limit must be between 1 and 500.");
        }

        if (query.From.HasValue && query.Until.HasValue && query.Until <= query.From)
        {
            throw new BankingRuleException("Audit log end time must be later than its start time.");
        }

        var logs = dbContext.AuditRecords.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.ActorId))
        {
            var actorId = query.ActorId.Trim();
            logs = logs.Where(item => item.ActorId == actorId);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            logs = logs.Where(item => item.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(query.TargetType))
        {
            var targetType = query.TargetType.Trim();
            logs = logs.Where(item => item.TargetType == targetType);
        }

        if (query.TargetId.HasValue)
        {
            logs = logs.Where(item => item.TargetId == query.TargetId.Value);
        }

        if (query.From.HasValue)
        {
            logs = logs.Where(item => item.OccurredAt >= query.From.Value);
        }

        if (query.Until.HasValue)
        {
            logs = logs.Where(item => item.OccurredAt < query.Until.Value);
        }

        return await logs
            .OrderByDescending(item => item.OccurredAt)
            .Take(query.Limit)
            .Select(item => new AuditLogDto(
                item.Id,
                item.ActorId,
                item.Action,
                item.TargetType,
                item.TargetId,
                item.CorrelationId,
                item.OccurredAt))
            .ToListAsync(cancellationToken);
    }

    private async Task<TransactionDto> PostAsync(
        TransactionType type,
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        decimal amount,
        string currencyCode,
        string idempotencyKey,
        string? description,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        if (amount <= 0 || decimal.Round(amount, 4) != amount)
        {
            throw new BankingRuleException("Amount must be positive and have no more than four decimal places.");
        }

        var normalizedCurrency = currencyCode.Trim().ToUpperInvariant();
        if (normalizedCurrency.Length != 3 || normalizedCurrency.Any(character => !char.IsAsciiLetter(character)))
        {
            throw new BankingRuleException("Currency must be a three-letter code.");
        }

        var normalizedKey = idempotencyKey.Trim();
        if (normalizedKey.Length is 0 or > 128)
        {
            throw new BankingRuleException("Idempotency key must contain between 1 and 128 characters.");
        }

        if (type == TransactionType.Transfer && sourceAccountId == destinationAccountId)
        {
            throw new BankingRuleException("Source and destination accounts must be different.");
        }

        var normalizedDescription = description?.Trim() ?? string.Empty;
        if (normalizedDescription.Length > 500)
        {
            throw new BankingRuleException("Description cannot exceed 500 characters.");
        }

        var existing = await dbContext.Transactions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.IdempotencyKey == normalizedKey, cancellationToken);
        if (existing is not null)
        {
            return ToDto(EnsureSameRequest(
                existing, type, sourceAccountId, destinationAccountId, amount, normalizedCurrency, normalizedDescription));
        }

        await using var dbTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            existing = await dbContext.Transactions.AsNoTracking()
                .SingleOrDefaultAsync(item => item.IdempotencyKey == normalizedKey, cancellationToken);
            if (existing is not null)
            {
                return ToDto(EnsureSameRequest(
                    existing, type, sourceAccountId, destinationAccountId, amount, normalizedCurrency, normalizedDescription));
            }

            var accountIds = new[] { sourceAccountId, destinationAccountId }
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .Order()
                .ToArray();

            foreach (var accountId in accountIds)
            {
                await dbContext.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM accounts WHERE \"Id\" = {accountId} FOR UPDATE",
                    cancellationToken);
            }

            var accounts = await dbContext.Accounts
                .Where(account => accountIds.Contains(account.Id))
                .ToDictionaryAsync(account => account.Id, cancellationToken);

            var source = sourceAccountId.HasValue
                ? accounts.GetValueOrDefault(sourceAccountId.Value)
                    ?? throw new ResourceNotFoundException("Source account was not found.")
                : null;
            var destination = destinationAccountId.HasValue
                ? accounts.GetValueOrDefault(destinationAccountId.Value)
                    ?? throw new ResourceNotFoundException("Destination account was not found.")
                : null;

            if (source is not null && source.CurrencyCode != normalizedCurrency ||
                destination is not null && destination.CurrencyCode != normalizedCurrency)
            {
                throw new BankingRuleException("Transaction currency must match every involved account.");
            }

            if (source is not null)
            {
                source.Debit(amount);
            }

            if (destination is not null)
            {
                destination.Credit(amount);
            }

            var cashAccountId = await GetLedgerAccountIdAsync("CASH-CLEARING", cancellationToken);
            var depositsAccountId = await GetLedgerAccountIdAsync("CUSTOMER-DEPOSITS", cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var transaction = BankingTransaction.Create(
                $"TXN-{Guid.NewGuid():N}",
                normalizedKey,
                type,
                sourceAccountId,
                destinationAccountId,
                amount,
                normalizedCurrency,
                normalizedDescription,
                now);

            JournalEntryLine[] journalLines = type switch
            {
                TransactionType.Deposit =>
                [
                    JournalEntryLine.Create(cashAccountId, amount, 0, normalizedCurrency),
                    JournalEntryLine.Create(depositsAccountId, 0, amount, normalizedCurrency)
                ],
                TransactionType.Withdrawal =>
                [
                    JournalEntryLine.Create(depositsAccountId, amount, 0, normalizedCurrency),
                    JournalEntryLine.Create(cashAccountId, 0, amount, normalizedCurrency)
                ],
                TransactionType.Transfer =>
                [
                    JournalEntryLine.Create(depositsAccountId, amount, 0, normalizedCurrency),
                    JournalEntryLine.Create(depositsAccountId, 0, amount, normalizedCurrency)
                ],
                _ => throw new BankingRuleException("Unsupported transaction type.")
            };

            transaction.AttachJournalEntry(JournalEntry.Create(transaction.Id, now, journalLines));
            dbContext.Transactions.Add(transaction);
            dbContext.AuditRecords.Add(CreateAudit(actorId, $"{type}Posted", "Transaction", transaction.Id, correlationId));
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
            return ToDto(transaction);
        }
        catch (DbUpdateConcurrencyException)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw new BankingConflictException("Account changed during posting. Retry with the same idempotency key.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
            existing = await dbContext.Transactions.AsNoTracking()
                .SingleOrDefaultAsync(item => item.IdempotencyKey == normalizedKey, cancellationToken);
            if (existing is null)
            {
                throw new BankingConflictException("A conflicting record prevented the transaction from posting.");
            }

            return ToDto(EnsureSameRequest(
                existing, type, sourceAccountId, destinationAccountId, amount, normalizedCurrency, normalizedDescription));
        }
    }

    private async Task<Guid> GetLedgerAccountIdAsync(string code, CancellationToken cancellationToken) =>
        await dbContext.LedgerAccounts
            .Where(account => account.Code == code)
            .Select(account => account.Id)
            .SingleAsync(cancellationToken);

    private static BankingTransaction EnsureSameRequest(
        BankingTransaction existing,
        TransactionType type,
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        decimal amount,
        string currencyCode,
        string description)
    {
        if (existing.Type != type ||
            existing.SourceAccountId != sourceAccountId ||
            existing.DestinationAccountId != destinationAccountId ||
            existing.Amount != amount ||
            existing.CurrencyCode != currencyCode ||
            existing.Description != description)
        {
            throw new BankingConflictException("Idempotency key was already used for a different request.");
        }

        return existing;
    }

    private static BankingTransaction EnsureSameReversal(
        BankingTransaction existing,
        Guid transactionId,
        string reason)
    {
        if (existing.Type != TransactionType.Reversal ||
            existing.ReversalOfTransactionId != transactionId ||
            existing.Description != reason)
        {
            throw new BankingConflictException("Idempotency key was already used for a different request.");
        }

        return existing;
    }

    private static string GenerateAccountNumber() =>
        $"1{Random.Shared.NextInt64(0, 100_000_000_000):D11}";

    private static AuditRecord CreateAudit(
        string actorId,
        string action,
        string targetType,
        Guid targetId,
        string correlationId) =>
        AuditRecord.Create(actorId, action, targetType, targetId, correlationId, DateTimeOffset.UtcNow);

    private static CustomerDto ToDto(Customer customer) =>
        new(
            customer.Id,
            customer.CustomerNumber,
            customer.FullName,
            customer.Email,
            customer.PhoneNumber,
            customer.Status.ToString(),
            customer.CreatedAt);

    private static AccountDto ToDto(BankAccount account) =>
        new(
            account.Id,
            account.AccountNumber,
            account.CustomerId,
            account.CurrencyCode,
            account.Status.ToString(),
            account.Balance,
            account.OpenedAt,
            account.ClosedAt);

    private static TransactionDto ToDto(BankingTransaction transaction) =>
        new(
            transaction.Id,
            transaction.Reference,
            transaction.Type.ToString(),
            transaction.Status.ToString(),
            transaction.SourceAccountId,
            transaction.DestinationAccountId,
            transaction.Amount,
            transaction.CurrencyCode,
            transaction.Description,
            transaction.CreatedAt,
            transaction.ReversalOfTransactionId,
            transaction.ReversedByTransactionId);

    private static KycDocumentDto ToDto(CustomerKycDocument document) =>
        new(
            document.Id,
            document.CustomerId,
            document.DocumentType,
            document.ReferenceCode,
            document.IssuedOn,
            document.ExpiresOn,
            document.Status.ToString(),
            document.RecordedAt,
            document.ReviewedAt,
            document.ReviewedBy);
}
