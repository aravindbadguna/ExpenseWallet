using ExpenseWallet.Application.Common.Interfaces;
using ExpenseWallet.Domain.Entities;
using ExpenseWallet.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using ExpenseWallet.Application.Common;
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
  
}

public class ExpenseService : IExpenseService
{
    private readonly IAppDbContext _db;

    public ExpenseService(IAppDbContext db)
    {
        _db = db;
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
                e.ReviewedAtUtc))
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

        return MapToResponse(claim, claim.Employee.FullName);
    }

    private static ExpenseClaimResponse MapToResponse(ExpenseClaim claim, string employeeName) =>
        new(claim.Id, claim.EmployeeUserId, employeeName, claim.Title, claim.Category,
            claim.Amount, claim.Status.ToString(), claim.RejectionReason, claim.CreatedAtUtc, claim.ReviewedAtUtc);
}