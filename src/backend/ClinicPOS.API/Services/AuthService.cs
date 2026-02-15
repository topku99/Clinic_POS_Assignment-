using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ClinicPOS.API.Data;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Models.Entities;

namespace ClinicPOS.API.Services;

public class AuthService
{
    private readonly ClinicDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(ClinicDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public string HashPassword(User user, string password)
    {
        return _passwordHasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Success || result == PasswordVerificationResult.SuccessRehashNeeded;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        // Bypass tenant filter for login — use IgnoreQueryFilters
        var user = await _db.Users
            .IgnoreQueryFilters()
            .Include(u => u.Tenant)
            .Include(u => u.UserBranches)
                .ThenInclude(ub => ub.Branch)
            .FirstOrDefaultAsync(u => u.Username == request.Username);

        if (user == null || !VerifyPassword(user, request.Password))
            return null;

        var token = GenerateJwtToken(user);

        return new LoginResponse
        {
            Token = token,
            User = new UserInfo
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role,
                TenantId = user.TenantId,
                TenantName = user.Tenant.Name,
                Branches = user.UserBranches.Select(ub => new BranchInfo
                {
                    Id = ub.Branch.Id,
                    Name = ub.Branch.Name
                }).ToList()
            }
        };
    }

    private string GenerateJwtToken(User user)
    {
        var secret = _config["Jwt:Secret"] ?? "YourSuperSecretKeyAtLeast32CharactersLong!!";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var branchIds = string.Join(",", user.UserBranches.Select(ub => ub.BranchId));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("TenantId", user.TenantId.ToString()),
            new Claim("BranchIds", branchIds)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "ClinicPOS",
            audience: _config["Jwt:Audience"] ?? "ClinicPOS",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
