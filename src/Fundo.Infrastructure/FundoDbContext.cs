using Fundo.Domain;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Infrastructure;

/// <summary>
/// Unit of work for the loan flow: Customer + LoanApplication + OutboxMessage
/// commit in ONE SaveChanges (REQ-API-02, REQ-OBX-01). The SSN blacklist is a
/// seeded table behind the ISsnBlacklist port (REQ-ENG-04).
/// </summary>
public sealed class FundoDbContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<LoanApplication> Applications => Set<LoanApplication>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<SsnBlacklistEntry> SsnBlacklistEntries => Set<SsnBlacklistEntry>();

    public FundoDbContext(DbContextOptions<FundoDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(customer =>
        {
            customer.HasKey(c => c.Id);
            customer.Property(c => c.FullName).HasMaxLength(200);
            customer.Property(c => c.Ssn).HasMaxLength(11);
            customer.Property(c => c.State).HasMaxLength(2);
            customer.HasIndex(c => c.Ssn).IsUnique(); // REQ-API-03: one customer per SSN
        });

        modelBuilder.Entity<LoanApplication>(application =>
        {
            application.HasKey(a => a.Id);
            application.Property(a => a.RequestedAmount).HasPrecision(18, 2);
            application.HasOne<Customer>()
                .WithMany()
                .HasForeignKey(a => a.CustomerId);
        });

        modelBuilder.Entity<OutboxMessage>(outbox =>
        {
            outbox.HasKey(m => m.Id);
            outbox.Property(m => m.EventType).HasMaxLength(32);
            outbox.HasIndex(m => m.ProcessedAt); // poller query: unprocessed rows
        });

        modelBuilder.Entity<SsnBlacklistEntry>(entry =>
        {
            entry.HasKey(e => e.Id);
            entry.Property(e => e.Ssn).HasMaxLength(11);
            entry.HasIndex(e => e.Ssn).IsUnique();
        });
    }
}
