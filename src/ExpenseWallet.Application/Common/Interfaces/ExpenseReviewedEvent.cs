namespace ExpenseWallet.Application.Common.Interfaces;

public record ExpenseReviewedEvent(
    int ClaimId,
    int EmployeeUserId,
    string EmployeeName,
    string Title,
    decimal Amount,
    string Status,
    string? RejectionReason,
    int ReviewedByUserId,
    DateTime ReviewedAtUtc);