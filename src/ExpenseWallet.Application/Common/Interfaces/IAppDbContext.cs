using ExpenseWallet.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace ExpenseWallet.Application.Common.Interfaces
{
    public interface IAppDbContext
    {
        DbSet<User> Users { get; }
        DbSet<Wallet> Wallets { get; }
        DbSet<Expense> Expenses { get; }
        DbSet<WalletTransaction> WalletTransactions { get; }
        DbSet<ExpenseClaim> ExpenseClaims { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
