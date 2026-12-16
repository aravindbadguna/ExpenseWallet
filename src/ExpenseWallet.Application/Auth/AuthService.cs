using ExpenseWallet.Application.Common.Interfaces;
using ExpenseWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExpenseWallet.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
}

public class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtGenerator;

    public AuthService(IAppDbContext db, IPasswordHasher passwordHasher, IJwtTokenGenerator jwtGenerator)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail, ct))
            throw new InvalidOperationException("Email is already registered.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = request.Role,
            Wallet = new Wallet { Balance = 10_000m }
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        var token = _jwtGenerator.GenerateToken(user);
        return new AuthResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), token);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        var token = _jwtGenerator.GenerateToken(user);
        return new AuthResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), token);
    }
}