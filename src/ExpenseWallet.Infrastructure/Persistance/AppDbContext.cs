using System.Reflection;
using ExpenseWallet.Application.Common.Interfaces;
using ExpenseWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExpenseWallet.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<ExpenseClaim> ExpenseClaims => Set<ExpenseClaim>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Automatically scans this assembly and applies all IEntityTypeConfiguration<T> classes
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}