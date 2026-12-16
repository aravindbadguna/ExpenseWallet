using ExpenseWallet.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExpenseWallet.Domain.Entities
{
    public class Expense
    {
        public int Id { get; set; }
        public int SubmittedByUserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;
        public int? ReviewedByManagerId { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public User SubmittedByUser { get; set; } = null!;
    }
}
