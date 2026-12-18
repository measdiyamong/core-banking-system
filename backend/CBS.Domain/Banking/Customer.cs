namespace CBS.Domain.Banking;

public sealed class Customer
{
    private Customer()
    {
    }

    public Guid Id { get; private set; }
    public string CustomerNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public CustomerStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Customer Register(
        string customerNumber,
        string fullName,
        string email,
        string phoneNumber,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new BankingRuleException("Customer name is required.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new BankingRuleException("Customer email is required.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new BankingRuleException("Customer phone number is required.");
        }

        return new Customer
        {
            Id = Guid.NewGuid(),
            CustomerNumber = customerNumber,
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Status = CustomerStatus.Active,
            CreatedAt = createdAt
        };
    }
}
