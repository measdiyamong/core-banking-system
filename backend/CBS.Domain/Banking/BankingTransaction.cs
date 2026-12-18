namespace CBS.Domain.Banking;

public sealed class BankingTransaction
{
    private BankingTransaction()
    {
    }

    public Guid Id { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; }
    public Guid? SourceAccountId { get; private set; }
    public Guid? DestinationAccountId { get; private set; }
    public Guid? ReversalOfTransactionId { get; private set; }
    public Guid? ReversedByTransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public JournalEntry JournalEntry { get; private set; } = null!;

    public static BankingTransaction Create(
        string reference,
        string idempotencyKey,
        TransactionType type,
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        decimal amount,
        string currencyCode,
        string description,
        DateTimeOffset createdAt,
        Guid? reversalOfTransactionId = null)
    {
        if (amount <= 0 || decimal.Round(amount, 4) != amount)
        {
            throw new BankingRuleException("Amount must be positive and have no more than four decimal places.");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new BankingRuleException("An idempotency key is required.");
        }

        if ((type == TransactionType.Reversal) != reversalOfTransactionId.HasValue)
        {
            throw new BankingRuleException("A reversal must reference the transaction it reverses.");
        }

        return new BankingTransaction
        {
            Id = Guid.NewGuid(),
            Reference = reference,
            IdempotencyKey = idempotencyKey.Trim(),
            Type = type,
            Status = TransactionStatus.Posted,
            SourceAccountId = sourceAccountId,
            DestinationAccountId = destinationAccountId,
            ReversalOfTransactionId = reversalOfTransactionId,
            Amount = amount,
            CurrencyCode = currencyCode,
            Description = description.Trim(),
            CreatedAt = createdAt
        };
    }

    public void AttachJournalEntry(JournalEntry journalEntry)
    {
        JournalEntry = journalEntry;
    }

    public void MarkReversed(Guid reversalTransactionId)
    {
        if (Type == TransactionType.Reversal || Status != TransactionStatus.Posted)
        {
            throw new BankingRuleException("Only a posted original transaction can be reversed.");
        }

        if (reversalTransactionId == Id)
        {
            throw new BankingRuleException("A transaction cannot reverse itself.");
        }

        Status = TransactionStatus.Reversed;
        ReversedByTransactionId = reversalTransactionId;
    }
}
