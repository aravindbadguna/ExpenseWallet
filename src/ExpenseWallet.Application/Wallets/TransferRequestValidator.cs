using FluentValidation;

namespace ExpenseWallet.Application.Wallets;

public class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.ReceiverUserId)
            .GreaterThan(0)
            .WithMessage("A valid receiver user ID is required.");

        RuleFor(x => x.Amount)
            .InclusiveBetween(1m, 500_000m)
            .WithMessage("Transfer amount must be between 1 and 500,000.");

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .WithMessage("IdempotencyKey is required to prevent duplicate transfers.");
    }
}