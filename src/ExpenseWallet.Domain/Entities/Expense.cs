using ExpenseWallet.Domain.Enums;

namespace ExpenseWallet.Domain.Entities;

public class Expense
{
    public int Id { get; set; }
    public int SubmittedByUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;
    public int? ReviewedByManagerId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Receipt metadata (Azure Blob Storage ready)
    public string? ReceiptFileName { get; set; }
    public string? ReceiptContentType { get; set; }
    public string? ReceiptStorageKey { get; set; }

    public User SubmittedByUser { get; set; } = null!;
}