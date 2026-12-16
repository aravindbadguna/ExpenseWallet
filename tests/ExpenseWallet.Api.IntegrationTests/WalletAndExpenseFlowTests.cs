using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExpenseWallet.Application.Auth;
using ExpenseWallet.Application.Expenses;
using ExpenseWallet.Application.Wallets;
using ExpenseWallet.Domain.Enums;

namespace ExpenseWallet.Api.IntegrationTests;

public class WalletAndExpenseFlowTests : IClassFixture<ExpenseWalletWebFactory>
{
    private readonly HttpClient _client;

    public WalletAndExpenseFlowTests(ExpenseWalletWebFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetMyWallet_WithoutToken_Returns401Unauthorized()
    {
        var response = await _client.GetAsync("/api/v1/wallets/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FullLifecycle_IdempotentTransfer_And_ManagerApproval_UpdatesBalancesAtomically()
    {
        // 1. Register Employee (Alice) and Manager (Bob)
        var aliceAuth = await RegisterAsync("Alice Test", "alice.int@test.com", UserRole.Employee);
        var bobAuth = await RegisterAsync("Bob Test", "bob.int@test.com", UserRole.Manager);

        // 2. Execute Transfer (2,500) twice with the SAME IdempotencyKey
        SetBearerToken(aliceAuth.AccessToken);
        var idempotencyKey = Guid.NewGuid();
        var transferRequest = new TransferRequest(bobAuth.UserId, 2500m, idempotencyKey);

        var firstTxResponse = await _client.PostAsJsonAsync("/api/v1/wallets/transfer", transferRequest);
        firstTxResponse.EnsureSuccessStatusCode();
        var tx1 = await firstTxResponse.Content.ReadFromJsonAsync<TransferResponse>();

        var retryTxResponse = await _client.PostAsJsonAsync("/api/v1/wallets/transfer", transferRequest);
        retryTxResponse.EnsureSuccessStatusCode();
        var tx2 = await retryTxResponse.Content.ReadFromJsonAsync<TransferResponse>();

        Assert.NotNull(tx1);
        Assert.NotNull(tx2);
        Assert.Equal(tx1.TransactionId, tx2.TransactionId);
        Assert.Equal(7500m, tx2.NewSenderBalance);

        // 3. Employee submits an expense claim (1,200)
        var submitResponse = await _client.PostAsJsonAsync(
            "/api/v1/expenses",
            new SubmitExpenseRequest("Cloud Hosting", "Infrastructure", 1200m));
        submitResponse.EnsureSuccessStatusCode();
        var claim = await submitResponse.Content.ReadFromJsonAsync<ExpenseClaimResponse>();
        Assert.NotNull(claim);

        // 4. Security check: Employee cannot approve their own claim (403 Forbidden)
        var forbiddenApprove = await _client.PostAsync($"/api/v1/expenses/{claim.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenApprove.StatusCode);

        // 5. Manager approves claim -> credits Employee wallet atomically
        SetBearerToken(bobAuth.AccessToken);
        var approveResponse = await _client.PostAsync($"/api/v1/expenses/{claim.Id}/approve", null);
        approveResponse.EnsureSuccessStatusCode();

        // 6. Verify Employee balance is 7,500 + 1,200 = 8,700
        SetBearerToken(aliceAuth.AccessToken);
        var wallet = await _client.GetFromJsonAsync<WalletSummaryResponse>("/api/v1/wallets/me");
        Assert.NotNull(wallet);
        Assert.Equal(8700m, wallet.Balance);
    }

    private async Task<AuthResponse> RegisterAsync(string name, string email, UserRole role)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest(name, email, "Password123!", role));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private void SetBearerToken(string token)
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}