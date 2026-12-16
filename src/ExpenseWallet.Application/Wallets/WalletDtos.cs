namespace ExpenseWallet.Application.Wallets;

public record TransferRequest(int ReceiverUserId, decimal Amount, Guid IdempotencyKey);
public record TransferResponse(int TransactionId, decimal NewSenderBalance, DateTime CreatedAtUtc);

public record WalletTransactionDto(
    int Id,
    string Direction,
    int CounterpartyUserId,
    string CounterpartyName,
    decimal Amount,
    DateTime CreatedAtUtc);

public record WalletSummaryResponse(
    int WalletId,
    decimal Balance,
    IReadOnlyList<WalletTransactionDto> RecentTransactions);