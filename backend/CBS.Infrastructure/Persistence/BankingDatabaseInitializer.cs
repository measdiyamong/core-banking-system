using CBS.Domain.Banking;
using Microsoft.EntityFrameworkCore;

namespace CBS.Infrastructure.Persistence;

public static class BankingDatabaseInitializer
{
    public static async Task InitializeAsync(BankingDbContext dbContext, CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        var existingCodes = await dbContext.LedgerAccounts
            .Select(account => account.Code)
            .ToListAsync(cancellationToken);

        if (!existingCodes.Contains("CASH-CLEARING"))
        {
            dbContext.LedgerAccounts.Add(LedgerAccount.Create("CASH-CLEARING", "Cash and Clearing", "Asset"));
        }

        if (!existingCodes.Contains("CUSTOMER-DEPOSITS"))
        {
            dbContext.LedgerAccounts.Add(LedgerAccount.Create("CUSTOMER-DEPOSITS", "Customer Deposit Liabilities", "Liability"));
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
