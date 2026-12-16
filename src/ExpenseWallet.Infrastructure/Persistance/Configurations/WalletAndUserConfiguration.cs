using ExpenseWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseWallet.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();

        // Unique index ensures two users can never register with the same email
        builder.HasIndex(u => u.Email).IsUnique();

        // 1-to-1 relationship between User and Wallet
        builder.HasOne(u => u.Wallet)
               .WithOne(w => w.User)
               .HasForeignKey<Wallet>(w => w.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Balance).HasPrecision(18, 2);

        // Extension method from Microsoft.EntityFrameworkCore (Relational)
        builder.ToTable(t => t.HasCheckConstraint("CK_Wallets_Balance_NonNegative", "[Balance] >= 0"));

        builder.Property(w => w.RowVersion).IsRowVersion();
    }
}