using System.Security.Claims;
using ExpenseWallet.Application.Common;
using ExpenseWallet.Application.Expenses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseWallet.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseClaimResponse>> Submit(
        [FromBody] SubmitExpenseRequest request,
        CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _expenseService.SubmitAsync(userId, request, ct);
        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ExpenseClaimResponse>>> GetClaims(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isManager = User.IsInRole("Manager");
        var claims = await _expenseService.GetClaimsAsync(userId, isManager, page, pageSize, ct);
        return Ok(claims);
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<ExpenseClaimResponse>> Approve(int id, CancellationToken ct)
    {
        var managerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _expenseService.ApproveAsync(id, managerId, ct);
        return Ok(result);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<ExpenseClaimResponse>> Reject(
        int id,
        [FromBody] RejectExpenseRequest request,
        CancellationToken ct)
    {
        var managerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _expenseService.RejectAsync(id, managerId, request.Reason, ct);
        return Ok(result);
    }
}