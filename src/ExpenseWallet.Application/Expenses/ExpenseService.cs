using ExpenseWallet.Application.Common;
using ExpenseWallet.Application.Common.Interfaces;
using ExpenseWallet.Domain.Entities;
using ExpenseWallet.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace ExpenseWallet.Application.Expenses;

public interface IExpenseService
{
    Task<ExpenseClaimResponse> SubmitAsync(int employeeUserId, SubmitExpenseRequest request, CancellationToken ct);
    Task<PagedResult<ExpenseClaimResponse>> GetClaimsAsync(
        int currentUserId,
        bool isManager,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default);
    Task<ExpenseClaimResponse> ApproveAsync(int claimId, int managerUserId, CancellationToken ct);
    Task<ExpenseClaimResponse> RejectAsync(int claimId, int managerUserId, string reason, CancellationToken ct);

    Task<ExpenseClaimResponse> UploadReceiptAsync(
        int claimId,
        int currentUserId,
        bool isManager,
        Stream fileStream,
        string fileName,
        string contentType,
        long fileSize,
        CancellationToken ct = default);

    Task<(Stream Stream, string ContentType, string FileName)?> DownloadReceiptAsync(
        int claimId,
        int currentUserId,
        bool isManager,
        CancellationToken ct = default);
}

public class ExpenseService : IExpenseService
{
    private static readonly HashSet<string> AllowedReceiptExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".pdf" };

    private const long MaxReceiptSizeBytes = 5 * 1024 * 1024; // 5 MB

    private readonly IAppDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly IDistributedCache _cache;
    private readonly IEventPublisher _eventPublisher;

    public ExpenseService(
        IAppDbContext db,
        IFileStorageService fileStorage,
        IDistributedCache cache,
        IEventPublisher eventPublisher)
    {
        _db = db;
        _fileStorage = fileStorage;
        _cache = cache;
        _eventPublisher = eventPublisher;
    }

    public async Task<ExpenseClaimResponse> SubmitAsync(int employeeUserId, SubmitExpenseRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            throw new ArgumentException("Expense amount must be greater than zero.");

        var employee = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == employeeUserId, ct)
            ?? throw new KeyNotFoundException("Employee not found.");

        var claim = new ExpenseClaim
        {
            EmployeeUserId = employeeUserId,
            Title = request.Title.Trim(),
            Category = request.Category.Trim(),
            Amount = request.Amount,
            Status = ExpenseStatus.Pending
        };

        _db.ExpenseClaims.Add(claim);
        await _db.SaveChangesAsync(ct);

        return MapToResponse(claim, employee.FullName);
    }

    public async Task<PagedResult<ExpenseClaimResponse>> GetClaimsAsync(
        int currentUserId,
        bool isManager,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.ExpenseClaims.AsNoTracking();

        if (!isManager)
            query = query.Where(e => e.EmployeeUserId == currentUserId);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(e => e.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new ExpenseClaimResponse(
                e.Id,
                e.EmployeeUserId,
                e.Employee.FullName,
                e.Title,
                e.Category,
                e.Amount,
                e.Status.ToString(),
                e.RejectionReason,
                e.CreatedAtUtc,
                e.ReviewedAtUtc,
                e.ReceiptFileName))
            .ToListAsync(ct);

        return new PagedResult<ExpenseClaimResponse>(items, page, pageSize, totalCount);
    }

    public async Task<ExpenseClaimResponse> ApproveAsync(int claimId, int managerUserId, CancellationToken ct)
    {
        var claim = await _db.ExpenseClaims
            .Include(e => e.Employee)
            .FirstOrDefaultAsync(e => e.Id == claimId, ct)
            ?? throw new KeyNotFoundException("Expense claim not found.");

        if (claim.Status != ExpenseStatus.Pending)
            throw new InvalidOperationException($"Cannot approve a claim that is already {claim.Status}.");

        if (claim.EmployeeUserId == managerUserId)
            throw new InvalidOperationException("Managers cannot approve their own expense claims.");

        var employeeWallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == claim.EmployeeUserId, ct)
            ?? throw new KeyNotFoundException("Employee wallet not found.");

        claim.Status = ExpenseStatus.Approved;
        claim.ReviewedByUserId = managerUserId;
        claim.ReviewedAtUtc = DateTime.UtcNow;

        employeeWallet.Balance += claim.Amount;

        await _db.SaveChangesAsync(ct);

        // Invalidate cached wallet summary for the employee
        await _cache.RemoveAsync($"wallet:{claim.EmployeeUserId}:10", ct);
        await _cache.RemoveAsync($"wallet:{claim.EmployeeUserId}:20", ct);

        await _eventPublisher.PublishAsync(
            "expense-reviewed",
            new ExpenseReviewedEvent(
                claim.Id,
                claim.EmployeeUserId,
                claim.Employee.FullName,
                claim.Title,
                claim.Amount,
                claim.Status.ToString(),
                claim.RejectionReason,
                managerUserId,
                claim.ReviewedAtUtc ?? DateTime.UtcNow),
            ct);

        return MapToResponse(claim, claim.Employee.FullName);
    }

    public async Task<ExpenseClaimResponse> RejectAsync(int claimId, int managerUserId, string reason, CancellationToken ct)
    {
        var claim = await _db.ExpenseClaims
            .Include(e => e.Employee)
            .FirstOrDefaultAsync(e => e.Id == claimId, ct)
            ?? throw new KeyNotFoundException("Expense claim not found.");

        if (claim.Status != ExpenseStatus.Pending)
            throw new InvalidOperationException($"Cannot reject a claim that is already {claim.Status}.");

        claim.Status = ExpenseStatus.Rejected;
        claim.ReviewedByUserId = managerUserId;
        claim.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Rejected by manager." : reason.Trim();
        claim.ReviewedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _eventPublisher.PublishAsync(
            "expense-reviewed",
            new ExpenseReviewedEvent(
                claim.Id,
                claim.EmployeeUserId,
                claim.Employee.FullName,
                claim.Title,
                claim.Amount,
                claim.Status.ToString(),
                claim.RejectionReason,
                managerUserId,
                claim.ReviewedAtUtc ?? DateTime.UtcNow),
            ct);

        return MapToResponse(claim, claim.Employee.FullName);
    }

    public async Task<ExpenseClaimResponse> UploadReceiptAsync(
        int claimId,
        int currentUserId,
        bool isManager,
        Stream fileStream,
        string fileName,
        string contentType,
        long fileSize,
        CancellationToken ct = default)
    {
        if (fileSize <= 0 || fileSize > MaxReceiptSizeBytes)
            throw new InvalidOperationException("Receipt must be between 1 byte and 5 MB.");

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedReceiptExtensions.Contains(extension))
            throw new InvalidOperationException("Only .jpg, .jpeg, .png, and .pdf files are allowed.");

        var claim = await _db.ExpenseClaims
            .Include(e => e.Employee)
            .FirstOrDefaultAsync(e => e.Id == claimId, ct)
            ?? throw new KeyNotFoundException("Expense claim not found.");

        if (claim.EmployeeUserId != currentUserId)
            throw new UnauthorizedAccessException("You can only upload receipts for your own claims.");

        if (claim.Status != ExpenseStatus.Pending)
            throw new InvalidOperationException($"Cannot upload or replace a receipt for a claim that is already {claim.Status}.");

        if (!string.IsNullOrEmpty(claim.ReceiptStorageKey))
        {
            await _fileStorage.DeleteAsync(claim.ReceiptStorageKey, ct);
        }

        var storageKey = await _fileStorage.UploadAsync(
            fileStream,
            contentType,
            extension.ToLowerInvariant(),
            $"receipts/{claim.Id}",
            ct);

        claim.ReceiptFileName = Path.GetFileName(fileName);
        claim.ReceiptContentType = contentType;
        claim.ReceiptStorageKey = storageKey;

        await _db.SaveChangesAsync(ct);

        return MapToResponse(claim, claim.Employee.FullName);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)?> DownloadReceiptAsync(
        int claimId,
        int currentUserId,
        bool isManager,
        CancellationToken ct = default)
    {
        var claim = await _db.ExpenseClaims
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == claimId, ct);

        if (claim is null || string.IsNullOrEmpty(claim.ReceiptStorageKey))
            return null;

        if (!isManager && claim.EmployeeUserId != currentUserId)
            throw new UnauthorizedAccessException("You do not have access to this receipt.");

        var stream = await _fileStorage.DownloadAsync(claim.ReceiptStorageKey, ct);
        if (stream is null)
            return null;

        return (
            stream,
            claim.ReceiptContentType ?? "application/octet-stream",
            claim.ReceiptFileName ?? $"receipt-{claim.Id}");
    }

    private static ExpenseClaimResponse MapToResponse(ExpenseClaim claim, string employeeName) =>
        new(
            claim.Id,
            claim.EmployeeUserId,
            employeeName,
            claim.Title,
            claim.Category,
            claim.Amount,
            claim.Status.ToString(),
            claim.RejectionReason,
            claim.CreatedAtUtc,
            claim.ReviewedAtUtc,
            claim.ReceiptFileName);
}