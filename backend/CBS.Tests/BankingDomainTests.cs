using CBS.Domain.Banking;

namespace CBS.Tests;

public sealed class BankingDomainTests
{
    [Fact]
    public void RegisterCustomer_TrimsRequiredDetails()
    {
        var customer = Customer.Register("CIF-1", "  Ada Lovelace  ", " ada@example.test ", " 555-0100 ", DateTimeOffset.UtcNow);

        Assert.Equal("Ada Lovelace", customer.FullName);
        Assert.Equal("ada@example.test", customer.Email);
        Assert.Equal("555-0100", customer.PhoneNumber);
        Assert.Equal(CustomerStatus.Active, customer.Status);
    }

    [Fact]
    public void OpenAccount_NormalizesCurrencyAndStartsAtZero()
    {
        var account = BankAccount.Open("100000000001", Guid.NewGuid(), "usd", DateTimeOffset.UtcNow);

        Assert.Equal("USD", account.CurrencyCode);
        Assert.Equal(0m, account.Balance);
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("U$D")]
    public void OpenAccount_RejectsInvalidCurrency(string currency)
    {
        Assert.Throws<BankingRuleException>(() =>
            BankAccount.Open("100000000001", Guid.NewGuid(), currency, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Debit_RejectsInsufficientFunds()
    {
        var account = BankAccount.Open("100000000001", Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);

        Assert.Throws<BankingRuleException>(() => account.Debit(1m));
        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void FrozenAccount_CannotBeDebitedOrCredited()
    {
        var account = BankAccount.Open("100000000001", Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        account.Freeze();

        Assert.Throws<BankingRuleException>(() => account.Credit(1m));
        Assert.Throws<BankingRuleException>(() => account.Debit(1m));
    }

    [Fact]
    public void JournalEntry_RejectsUnbalancedLines()
    {
        var lines = new[]
        {
            JournalEntryLine.Create(Guid.NewGuid(), 25m, 0m, "USD"),
            JournalEntryLine.Create(Guid.NewGuid(), 0m, 24m, "USD")
        };

        Assert.Throws<BankingRuleException>(() =>
            JournalEntry.Create(Guid.NewGuid(), DateTimeOffset.UtcNow, lines));
    }

    [Fact]
    public void JournalLine_RequiresExactlyOnePositiveSide()
    {
        Assert.Throws<BankingRuleException>(() =>
            JournalEntryLine.Create(Guid.NewGuid(), 10m, 10m, "USD"));
        Assert.Throws<BankingRuleException>(() =>
            JournalEntryLine.Create(Guid.NewGuid(), 0m, 0m, "USD"));
    }

    [Fact]
    public void BankAccount_RejectsMoreThanFourFractionalDigits()
    {
        var account = BankAccount.Open("100000000001", Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);

        Assert.Throws<BankingRuleException>(() => account.Credit(0.00001m));
    }

    [Fact]
    public void CloseAccount_RequiresZeroBalanceAndPreventsFurtherPosting()
    {
        var account = BankAccount.Open("100000000001", Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        account.Credit(10m);

        Assert.Throws<BankingRuleException>(() => account.Close(DateTimeOffset.UtcNow));
        account.Debit(10m);
        account.Close(DateTimeOffset.UtcNow);

        Assert.Equal(AccountStatus.Closed, account.Status);
        Assert.Throws<BankingRuleException>(() => account.Credit(1m));
    }

    [Fact]
    public void ReversalAdjustment_AllowsFrozenAccountsButNeverNegativeOrClosedBalances()
    {
        var account = BankAccount.Open("100000000001", Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        account.Credit(5m);
        account.Freeze();
        account.ApplyReversal(-5m);

        Assert.Equal(0m, account.Balance);
        Assert.Throws<BankingRuleException>(() => account.ApplyReversal(-1m));

        account.Unfreeze();
        account.Close(DateTimeOffset.UtcNow);
        Assert.Throws<BankingRuleException>(() => account.ApplyReversal(1m));
    }

    [Fact]
    public void Reversal_MarksOriginalOnceAndRequiresOriginalTransactionReference()
    {
        var accountId = Guid.NewGuid();
        var original = BankingTransaction.Create(
            "TXN-original",
            "key-original",
            TransactionType.Deposit,
            null,
            accountId,
            10m,
            "USD",
            "deposit",
            DateTimeOffset.UtcNow);
        var reversal = BankingTransaction.Create(
            "TXN-reversal",
            "key-reversal",
            TransactionType.Reversal,
            accountId,
            null,
            10m,
            "USD",
            "correction",
            DateTimeOffset.UtcNow,
            original.Id);

        original.MarkReversed(reversal.Id);

        Assert.Equal(TransactionStatus.Reversed, original.Status);
        Assert.Equal(reversal.Id, original.ReversedByTransactionId);
        Assert.Throws<BankingRuleException>(() => original.MarkReversed(reversal.Id));
        Assert.Throws<BankingRuleException>(() => BankingTransaction.Create(
            "TXN-invalid",
            "key-invalid",
            TransactionType.Reversal,
            accountId,
            null,
            1m,
            "USD",
            "invalid",
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void KycDocument_ReviewIsSingleUseAndRejectsInvalidMetadata()
    {
        var document = CustomerKycDocument.Record(
            Guid.NewGuid(),
            "Passport",
            "SYNTH-123",
            new DateOnly(2020, 1, 1),
            new DateOnly(2030, 1, 1),
            DateTimeOffset.UtcNow);

        document.Review(true, "staff-1", DateTimeOffset.UtcNow);

        Assert.Equal(KycDocumentStatus.Verified, document.Status);
        Assert.Equal("staff-1", document.ReviewedBy);
        Assert.Throws<BankingRuleException>(() => document.Review(false, "staff-2", DateTimeOffset.UtcNow));
        Assert.Throws<BankingRuleException>(() => CustomerKycDocument.Record(
            Guid.NewGuid(),
            "Passport",
            "SYNTH-456",
            new DateOnly(2030, 1, 1),
            new DateOnly(2020, 1, 1),
            DateTimeOffset.UtcNow));
        Assert.Throws<BankingRuleException>(() => CustomerKycDocument.Record(
            Guid.NewGuid(),
            "Passport",
            "REAL12345",
            null,
            null,
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void KycDocument_RejectsVerificationAfterExpiry()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var expiredDocument = CustomerKycDocument.Record(
            Guid.NewGuid(),
            "Passport",
            "SYNTH-EXPIRED",
            null,
            today.AddDays(-1),
            DateTimeOffset.UtcNow);

        Assert.Throws<BankingRuleException>(() =>
            expiredDocument.Review(true, "staff-1", DateTimeOffset.UtcNow));
        expiredDocument.Review(false, "staff-1", DateTimeOffset.UtcNow);
        Assert.Equal(KycDocumentStatus.Rejected, expiredDocument.Status);
    }
}
