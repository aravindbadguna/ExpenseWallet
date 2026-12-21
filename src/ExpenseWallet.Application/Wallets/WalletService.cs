using System.Text.Json;
using ExpenseWallet.Application.Common.Interfaces;
using ExpenseWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace ExpenseWallet.Application.Wallets;

public interface IWalletService
{
    Task<TransferResponse> TransferAsync(int senderUserId, TransferRequest request, CancellationToken ct);
    Task<WalletSummaryResponse> GetMyWalletAsync(int userId, int take, CancellationToken ct);
}

public class WalletService : IWalletService
{
    private readonly IAppDbContext _db;
    private readonly IDistributedCache _cache;

    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
    };

    public WalletService(IAppDbContext db, IDistributedCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<TransferResponse> TransferAsync(int senderUserId, TransferRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            throw new ArgumentException("Transfer amount must be greater than zero.");

        if (senderUserId == request.ReceiverUserId)
            throw new InvalidOperationException("Cannot transfer money to your own wallet.");

        // 1. Idempotency Check: Return the existing receipt if this key already succeeded
        var existingTx = await _db.WalletTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdempotencyKey == request.IdempotencyKey, ct);

        if (existingTx is not null)
        {
            var currentBalance = await _db.Wallets
                .Where(w => w.UserId == senderUserId)
                .Select(w => w.Balance)
                .FirstAsync(ct);

            return new TransferResponse(existingTx.Id, currentBalance, existingTx.CreatedAtUtc);
        }

        // 2. Load both wallets WITH tracking to apply balance updates
        var senderWallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == senderUserId, ct)
            ?? throw new KeyNotFoundException("Sender wallet not found.");

        var receiverWallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == request.ReceiverUserId, ct)
            ?? throw new KeyNotFoundException("Receiver wallet not found.");

        if (senderWallet.Balance < request.Amount)
            throw new InvalidOperationException("Insufficient wallet balance.");

        // 3. Apply changes atomically inside SaveChangesAsync
        senderWallet.Balance -= request.Amount;
        receiverWallet.Balance += request.Amount;

        var transaction = new WalletTransaction
        {
            SenderUserId = senderUserId,
            ReceiverUserId = request.ReceiverUserId,
            Amount = request.Amount,
            IdempotencyKey = request.IdempotencyKey
        };

        _db.WalletTransactions.Add(transaction);
        await _db.SaveChangesAsync(ct);

        // 4. Invalidate cached wallet summaries for both users (default take = 10 & 20)
        await InvalidateWalletCacheAsync(senderUserId, ct);
        await InvalidateWalletCacheAsync(request.ReceiverUserId, ct);

        return new TransferResponse(transaction.Id, senderWallet.Balance, transaction.CreatedAtUtc);
    }

    public async Task<WalletSummaryResponse> GetMyWalletAsync(int userId, int take, CancellationToken ct)
    {
        var clampedTake = Math.Clamp(take, 1, 50);
        var cacheKey = GetCacheKey(userId, clampedTake);

        var cachedJson = await _cache.GetStringAsync(cacheKey, ct);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            var cached = JsonSerializer.Deserialize<WalletSummaryResponse>(cachedJson);
            if (cached is not null)
                return cached;
        }

        var wallet = await _db.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => new { w.Id, w.Balance })
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException("Wallet not found.");

        var transactions = await _db.WalletTransactions
            .AsNoTracking()
            .Where(t => t.SenderUserId == userId || t.ReceiverUserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(clampedTake)
            .Select(t => new WalletTransactionDto(
                t.Id,
                t.SenderUserId == userId ? "DEBIT" : "CREDIT",
                t.SenderUserId == userId ? t.ReceiverUserId : t.SenderUserId,
                t.SenderUserId == userId ? t.Receiver.FullName : t.Sender.FullName,
                t.Amount,
                t.CreatedAtUtc))
            .ToListAsync(ct);

        var response = new WalletSummaryResponse(wallet.Id, wallet.Balance, transactions);

        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(response), CacheOptions, ct);

        return response;
    }

    private static string GetCacheKey(int userId, int take) => $"wallet:{userId}:{take}";

    private async Task InvalidateWalletCacheAsync(int userId, CancellationToken ct)
    {
        await _cache.RemoveAsync(GetCacheKey(userId, 10), ct);
        await _cache.RemoveAsync(GetCacheKey(userId, 20), ct);
    }
}