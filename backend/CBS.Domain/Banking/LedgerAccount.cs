namespace CBS.Domain.Banking;

public sealed class LedgerAccount
{
    private LedgerAccount()
    {
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string AccountClass { get; private set; } = string.Empty;

    public static LedgerAccount Create(string code, string name, string accountClass) =>
        new()
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            AccountClass = accountClass
        };
}
