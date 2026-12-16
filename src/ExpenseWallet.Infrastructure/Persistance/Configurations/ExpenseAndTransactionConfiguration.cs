using ExpenseWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseWallet.Infrastructure.Persistence.Configurations;

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Amount).HasPrecision(18, 2);

        // Composite Index: Optimizes dashboard queries filtering by Status and sorting by CreatedAtUtc
        builder.HasIndex(e => new { e.Status, e.CreatedAtUtc });

        builder.HasOne(e => e.SubmittedByUser)
               .WithMany(u => u.Expenses)
               .HasForeignKey(e => e.SubmittedByUserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

public class WalletTransactionConfiguration : IEntityTypeConfiguration<WalletTransaction>
{
    public void Configure(EntityTypeBuilder<WalletTransaction> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Amount).HasPrecision(18, 2);

        builder.HasIndex(t => t.IdempotencyKey).IsUnique();

        builder.HasOne(t => t.Sender)
            .WithMany()
            .HasForeignKey(t => t.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Receiver)
            .WithMany()
            .HasForeignKey(t => t.ReceiverUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}