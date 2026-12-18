namespace CBS.Domain.Banking;

public enum CustomerStatus
{
    Active,
    Inactive
}

public enum AccountStatus
{
    Active,
    Frozen,
    Closed
}

public enum TransactionType
{
    Deposit,
    Withdrawal,
    Transfer,
    Reversal
}

public enum TransactionStatus
{
    Posted,
    Reversed
}

public enum KycDocumentStatus
{
    Pending,
    Verified,
    Rejected
}
