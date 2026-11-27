using Atm.Domain;
using Microsoft.EntityFrameworkCore;

namespace Atm.Infrastructure;

/// <summary>
/// Maps the persistence-ignorant domain model with the fluent API, so the Domain project
/// carries no EF attributes or references.
/// </summary>
public sealed class AtmDbContext(DbContextOptions<AtmDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(account =>
        {
            account.ToTable("Accounts");
            account.HasKey(a => a.Id);
            account.Property(a => a.Id).ValueGeneratedNever().HasMaxLength(64);
            account.Property(a => a.Name).IsRequired().HasMaxLength(100);
            account.Property(a => a.Balance).HasPrecision(18, 2);

            // The aggregate exposes a read-only view; EF fills the private _transactions field.
            account.HasMany(a => a.Transactions)
                .WithOne()
                .HasForeignKey(t => t.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            account.Navigation(a => a.Transactions).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Transaction>(tx =>
        {
            tx.ToTable("Transactions");
            tx.HasKey(t => t.Id);
            tx.Property(t => t.Id).ValueGeneratedNever(); // ids are assigned by the domain
            tx.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);
            tx.Property(t => t.Amount).HasPrecision(18, 2);
            tx.Property(t => t.BalanceAfter).HasPrecision(18, 2);
            tx.Property(t => t.Description).IsRequired().HasMaxLength(200);
            tx.HasIndex(t => new { t.AccountId, t.Sequence }).IsUnique();
        });
    }
}
