using System.Security.Claims;
using ExpenseWallet.Application.Wallets;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseWallet.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize] // Blocks unauthenticated requests with 401
public class WalletsController : ControllerBase
{
    private readonly IWalletService _walletService;
    private readonly IValidator<TransferRequest> _validator;

    public WalletsController(IWalletService walletService, IValidator<TransferRequest> validator)
    {
        _walletService = walletService;
        _validator = validator;
    }

    [HttpGet("me")]
    public async Task<ActionResult<WalletSummaryResponse>> GetMyWallet(
        [FromQuery] int take = 20,
        CancellationToken ct = default)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var summary = await _walletService.GetMyWalletAsync(userId, take, ct);
        return Ok(summary);
    }

    [HttpPost("transfer")]
    public async Task<ActionResult<TransferResponse>> Transfer(
        [FromBody] TransferRequest request,
        CancellationToken ct)
    {
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID claim missing from token.");

        var senderUserId = int.Parse(userIdClaim);

        var result = await _walletService.TransferAsync(senderUserId, request, ct);
        return Ok(result);
    }
}