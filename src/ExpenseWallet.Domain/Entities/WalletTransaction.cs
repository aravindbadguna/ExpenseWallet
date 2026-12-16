using System;
using System.Collections.Generic;
using System.Text;

namespace ExpenseWallet.Domain.Entities
{
    public class WalletTransaction
    {
        public int Id { get; set; }
        public int SenderUserId { get; set; }
        public User Sender { get; set; } = null!; 
        public int ReceiverUserId { get; set; }
        public User Receiver { get; set; } = null!;
        public decimal Amount { get; set; }

        // Prevents duplicate transfers if React retries a timed-out request
        public Guid IdempotencyKey { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
