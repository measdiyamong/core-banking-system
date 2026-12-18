namespace CBS.Domain.Banking;

public sealed class BankingRuleException(string message) : Exception(message);
