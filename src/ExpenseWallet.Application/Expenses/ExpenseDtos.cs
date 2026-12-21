namespace ExpenseWallet.Application.Expenses;

public record SubmitExpenseRequest(string Title, string Category, decimal Amount);
public record RejectExpenseRequest(string Reason);

public record ExpenseClaimResponse(
    int Id,
    int EmployeeUserId,
    string EmployeeName,
    string Title,
    string Category,
    decimal Amount,
    string Status,
    string? RejectionReason,
    DateTime CreatedAtUtc,
    DateTime? ReviewedAtUtc,
    string? ReceiptFileName = null);