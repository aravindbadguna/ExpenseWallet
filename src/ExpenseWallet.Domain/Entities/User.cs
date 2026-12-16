using System;
using System.Collections.Generic;
using System.Text;
using ExpenseWallet.Domain.Enums;

namespace ExpenseWallet.Domain.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Employee;
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Wallet? Wallet { get; set; }
        public ICollection<Expense> Expenses { get; set; } = [];
    }
}
