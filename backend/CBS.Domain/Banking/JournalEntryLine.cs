namespace CBS.Domain.Banking;

public sealed class JournalEntryLine
{
    private JournalEntryLine()
    {
    }

    public Guid Id { get; private set; }
    public Guid JournalEntryId { get; private set; }
    public Guid LedgerAccountId { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;

    public static JournalEntryLine Create(
        Guid ledgerAccountId,
        decimal debitAmount,
        decimal creditAmount,
        string currencyCode)
    {
        var hasDebit = debitAmount > 0;
        var hasCredit = creditAmount > 0;
        if (hasDebit == hasCredit)
        {
            throw new BankingRuleException("A journal line must contain either a debit or a credit.");
        }

        return new JournalEntryLine
        {
            Id = Guid.NewGuid(),
            LedgerAccountId = ledgerAccountId,
            DebitAmount = debitAmount,
            CreditAmount = creditAmount,
            CurrencyCode = currencyCode
        };
    }
}
