namespace CBS.Domain.Banking;

public sealed class BankAccount
{
    private BankAccount()
    {
    }

    public Guid Id { get; private set; }
    public string AccountNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Customer? Customer { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public AccountStatus Status { get; private set; }
    public decimal Balance { get; private set; }
    public int Version { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public static BankAccount Open(
        string accountNumber,
        Guid customerId,
        string currencyCode,
        DateTimeOffset openedAt)
    {
        var normalizedCurrency = currencyCode.Trim().ToUpperInvariant();
        if (normalizedCurrency.Length != 3 || normalizedCurrency.Any(character => !char.IsAsciiLetter(character)))
        {
            throw new BankingRuleException("Currency must be a three-letter code.");
        }

        return new BankAccount
        {
            Id = Guid.NewGuid(),
            AccountNumber = accountNumber,
            CustomerId = customerId,
            CurrencyCode = normalizedCurrency,
            Status = AccountStatus.Active,
            OpenedAt = openedAt
        };
    }

    public void Credit(decimal amount)
    {
        EnsurePositiveAmount(amount);
        EnsureActive();
        Balance += amount;
        Version++;
    }

    public void Debit(decimal amount)
    {
        EnsurePositiveAmount(amount);
        EnsureActive();
        if (Balance < amount)
        {
            throw new BankingRuleException("Insufficient available funds.");
        }

        Balance -= amount;
        Version++;
    }

    public void ApplyReversal(decimal balanceAdjustment)
    {
        EnsurePositiveAmount(Math.Abs(balanceAdjustment));
        if (Status == AccountStatus.Closed)
        {
            throw new BankingRuleException("A closed account cannot be adjusted by a reversal.");
        }

        if (Balance + balanceAdjustment < 0)
        {
            throw new BankingRuleException("Reversal would create a negative account balance.");
        }

        Balance += balanceAdjustment;
        Version++;
    }

    public void Freeze()
    {
        if (Status != AccountStatus.Active)
        {
            throw new BankingRuleException("Only an active account can be frozen.");
        }

        Status = AccountStatus.Frozen;
        Version++;
    }

    public void Unfreeze()
    {
        if (Status != AccountStatus.Frozen)
        {
            throw new BankingRuleException("Only a frozen account can be unfrozen.");
        }

        Status = AccountStatus.Active;
        Version++;
    }

    public void Close(DateTimeOffset closedAt)
    {
        if (Status == AccountStatus.Closed)
        {
            throw new BankingRuleException("Account is already closed.");
        }

        if (Balance != 0)
        {
            throw new BankingRuleException("Account balance must be zero before it can be closed.");
        }

        Status = AccountStatus.Closed;
        ClosedAt = closedAt;
        Version++;
    }

    private void EnsureActive()
    {
        if (Status != AccountStatus.Active)
        {
            throw new BankingRuleException("Account is not active.");
        }
    }

    private static void EnsurePositiveAmount(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 4) != amount)
        {
            throw new BankingRuleException("Amount must be positive and have no more than four decimal places.");
        }
    }
}
