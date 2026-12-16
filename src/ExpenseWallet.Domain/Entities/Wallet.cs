using System;
using System.Collections.Generic;
using System.Text;

namespace ExpenseWallet.Domain.Entities
{
    public class Wallet
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public decimal Balance { get; set; }

        // SQL Server rowversion token to prevent double-spend race conditions
        public byte[] RowVersion { get; set; } = [];

        public User User { get; set; } = null!;
    }
}
