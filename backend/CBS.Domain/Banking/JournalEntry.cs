namespace CBS.Domain.Banking;

public sealed class JournalEntry
{
    private JournalEntry()
    {
    }

    public Guid Id { get; private set; }
    public Guid TransactionId { get; private set; }
    public BankingTransaction? Transaction { get; private set; }
    public DateTimeOffset PostedAt { get; private set; }
    public ICollection<JournalEntryLine> Lines { get; private set; } = new List<JournalEntryLine>();

    public static JournalEntry Create(
        Guid transactionId,
        DateTimeOffset postedAt,
        IEnumerable<JournalEntryLine> lines)
    {
        var entryLines = lines.ToList();
        if (entryLines.Count < 2)
        {
            throw new BankingRuleException("A journal entry must contain at least two lines.");
        }

        if (entryLines.Sum(line => line.DebitAmount) != entryLines.Sum(line => line.CreditAmount))
        {
            throw new BankingRuleException("Journal entry debits must equal credits.");
        }

        return new JournalEntry
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            PostedAt = postedAt,
            Lines = entryLines
        };
    }
}
