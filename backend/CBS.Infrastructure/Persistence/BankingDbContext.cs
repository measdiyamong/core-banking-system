using CBS.Domain.Banking;
using CBS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CBS.Infrastructure.Persistence;

public sealed class BankingDbContext(DbContextOptions<BankingDbContext> options)
    : IdentityDbContext<StaffUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerKycDocument> CustomerKycDocuments => Set<CustomerKycDocument>();
    public DbSet<BankAccount> Accounts => Set<BankAccount>();
    public DbSet<BankingTransaction> Transactions => Set<BankingTransaction>();
    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(customer => customer.Id);
            entity.HasIndex(customer => customer.CustomerNumber).IsUnique();
            entity.Property(customer => customer.CustomerNumber).HasMaxLength(40).IsRequired();
            entity.Property(customer => customer.FullName).HasMaxLength(200).IsRequired();
            entity.Property(customer => customer.Email).HasMaxLength(320).IsRequired();
            entity.Property(customer => customer.PhoneNumber).HasMaxLength(40).IsRequired();
            entity.Property(customer => customer.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(customer => customer.FullName);
        });

        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.ToTable("accounts", table =>
            {
                table.HasCheckConstraint("ck_accounts_balance_nonnegative", "\"Balance\" >= 0");
                table.HasCheckConstraint("ck_accounts_currency_length", "length(\"CurrencyCode\") = 3");
            });
            entity.HasKey(account => account.Id);
            entity.HasIndex(account => account.AccountNumber).IsUnique();
            entity.HasIndex(account => account.CustomerId);
            entity.Property(account => account.AccountNumber).HasMaxLength(24).IsRequired();
            entity.Property(account => account.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(account => account.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(account => account.Balance).HasPrecision(19, 4);
            entity.Property(account => account.Version).IsConcurrencyToken();
            entity.HasOne(account => account.Customer)
                .WithMany()
                .HasForeignKey(account => account.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerKycDocument>(entity =>
        {
            entity.ToTable("customer_kyc_documents");
            entity.HasKey(document => document.Id);
            entity.HasIndex(document => document.CustomerId);
            entity.Property(document => document.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(document => document.ReferenceCode).HasMaxLength(64).IsRequired();
            entity.Property(document => document.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(document => document.ReviewedBy).HasMaxLength(128);
            entity.HasOne<Customer>()
                .WithMany()
                .HasForeignKey(document => document.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BankingTransaction>(entity =>
        {
            entity.ToTable("transactions", table =>
                table.HasCheckConstraint("ck_transactions_amount_positive", "\"Amount\" > 0"));
            entity.HasKey(transaction => transaction.Id);
            entity.HasIndex(transaction => transaction.Reference).IsUnique();
            entity.HasIndex(transaction => transaction.IdempotencyKey).IsUnique();
            entity.HasIndex(transaction => transaction.CreatedAt);
            entity.HasIndex(transaction => transaction.ReversalOfTransactionId).IsUnique();
            entity.HasIndex(transaction => transaction.ReversedByTransactionId).IsUnique();
            entity.Property(transaction => transaction.Reference).HasMaxLength(40).IsRequired();
            entity.Property(transaction => transaction.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(transaction => transaction.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(transaction => transaction.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(transaction => transaction.Amount).HasPrecision(19, 4);
            entity.Property(transaction => transaction.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(transaction => transaction.Description).HasMaxLength(500).IsRequired();
            entity.HasOne<BankAccount>()
                .WithMany()
                .HasForeignKey(transaction => transaction.SourceAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>()
                .WithMany()
                .HasForeignKey(transaction => transaction.DestinationAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankingTransaction>()
                .WithMany()
                .HasForeignKey(transaction => transaction.ReversalOfTransactionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankingTransaction>()
                .WithMany()
                .HasForeignKey(transaction => transaction.ReversedByTransactionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(transaction => transaction.JournalEntry)
                .WithOne(entry => entry.Transaction)
                .HasForeignKey<JournalEntry>(entry => entry.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LedgerAccount>(entity =>
        {
            entity.ToTable("chart_of_accounts");
            entity.HasKey(account => account.Id);
            entity.HasIndex(account => account.Code).IsUnique();
            entity.Property(account => account.Code).HasMaxLength(40).IsRequired();
            entity.Property(account => account.Name).HasMaxLength(200).IsRequired();
            entity.Property(account => account.AccountClass).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.ToTable("journal_entries");
            entity.HasKey(entry => entry.Id);
            entity.HasIndex(entry => entry.TransactionId).IsUnique();
            entity.HasIndex(entry => entry.PostedAt);
            entity.HasMany(entry => entry.Lines)
                .WithOne()
                .HasForeignKey(line => line.JournalEntryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<JournalEntryLine>(entity =>
        {
            entity.ToTable("journal_entry_lines", table =>
                table.HasCheckConstraint(
                    "ck_journal_lines_one_side",
                    "(\"DebitAmount\" > 0 AND \"CreditAmount\" = 0) OR (\"CreditAmount\" > 0 AND \"DebitAmount\" = 0)"));
            entity.HasKey(line => line.Id);
            entity.HasIndex(line => line.LedgerAccountId);
            entity.Property(line => line.DebitAmount).HasPrecision(19, 4);
            entity.Property(line => line.CreditAmount).HasPrecision(19, 4);
            entity.Property(line => line.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasOne<LedgerAccount>()
                .WithMany()
                .HasForeignKey(line => line.LedgerAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditRecord>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(record => record.Id);
            entity.HasIndex(record => record.OccurredAt);
            entity.HasIndex(record => record.TargetType).HasDatabaseName("ix_audit_logs_target");
            entity.Property(record => record.ActorId).HasMaxLength(128).IsRequired();
            entity.Property(record => record.Action).HasMaxLength(80).IsRequired();
            entity.Property(record => record.TargetType).HasMaxLength(80).IsRequired();
            entity.Property(record => record.CorrelationId).HasMaxLength(128).IsRequired();
        });
    }

    public override int SaveChanges()
    {
        EnsureAuditRecordsAreAppendOnly();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureAuditRecordsAreAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnsureAuditRecordsAreAppendOnly();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureAuditRecordsAreAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnsureAuditRecordsAreAppendOnly()
    {
        if (ChangeTracker.Entries<AuditRecord>()
            .Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException("Audit records are append-only.");
        }
    }
}
