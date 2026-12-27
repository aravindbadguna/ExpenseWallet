using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace ExpenseWallet.Functions;

public class ExpenseReviewedFunction
{
    private readonly ILogger<ExpenseReviewedFunction> _logger;

    public ExpenseReviewedFunction(ILogger<ExpenseReviewedFunction> logger)
    {
        _logger = logger;
    }

    [Function(nameof(ExpenseReviewedFunction))]
    public async Task Run(
        [ServiceBusTrigger("expense-reviewed", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions)
    {
        var payload = message.Body.ToString();
        _logger.LogInformation(
            "Received message {MessageId} from expense-reviewed queue: {Payload}",
            message.MessageId,
            payload);

        var reviewedEvent = JsonSerializer.Deserialize<ExpenseReviewedPayload>(payload);
        if (reviewedEvent is null)
        {
            _logger.LogWarning("Could not deserialize ExpenseReviewedEvent payload.");
            await messageActions.DeadLetterMessageAsync(message);
            return;
        }

        // Downstream work goes here (e.g., send email via ACS/SendGrid, write audit log, notify Slack/Teams)
        _logger.LogInformation(
            "Processed claim #{ClaimId} ({Title}) for {EmployeeName} — Status: {Status}, Amount: {Amount:C}",
            reviewedEvent.ClaimId,
            reviewedEvent.Title,
            reviewedEvent.EmployeeName,
            reviewedEvent.Status,
            reviewedEvent.Amount);

        await messageActions.CompleteMessageAsync(message);
    }

    private sealed record ExpenseReviewedPayload(
        int ClaimId,
        int EmployeeUserId,
        string EmployeeName,
        string Title,
        decimal Amount,
        string Status,
        string? RejectionReason,
        int ReviewedByUserId,
        DateTime ReviewedAtUtc);
}