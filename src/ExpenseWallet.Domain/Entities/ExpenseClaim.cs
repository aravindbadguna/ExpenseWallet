using ExpenseWallet.Domain.Enums;

namespace ExpenseWallet.Domain.Entities;

public class ExpenseClaim
{
    public int Id { get; set; }
    public int EmployeeUserId { get; set; }
    public User Employee { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;

    public int? ReviewedByUserId { get; set; }
    public User? ReviewedBy { get; set; }
    public string? RejectionReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
}