namespace CBS.Application.Banking;

public sealed class ResourceNotFoundException(string message) : Exception(message);

public sealed class BankingConflictException(string message) : Exception(message);
