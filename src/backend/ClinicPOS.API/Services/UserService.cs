using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Data;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Models.Entities;

namespace ClinicPOS.API.Services;

public class UserService
{
    private readonly ClinicDbContext _db;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public UserService(ClinicDbContext db)
    {
        _db = db;
    }

    public async Task<UserInfo> CreateAsync(Guid tenantId, CreateUserRequest request)
    {
        var validRoles = new[] { "Admin", "User", "Viewer" };
        if (!validRoles.Contains(request.Role))
            throw new ArgumentException($"Invalid role. Must be one of: {string.Join(", ", validRoles)}");

        var user = new User
        {
            TenantId = tenantId,
            Username = request.Username.Trim(),
            Role = request.Role,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return new UserInfo
        {
            Id = user.Id,
            Username = user.Username,
            Role = user.Role,
            TenantId = user.TenantId,
            Branches = new List<BranchInfo>()
        };
    }

    public async Task<bool> AssignRoleAsync(Guid userId, string role)
    {
        var validRoles = new[] { "Admin", "User", "Viewer" };
        if (!validRoles.Contains(role))
            throw new ArgumentException($"Invalid role. Must be one of: {string.Join(", ", validRoles)}");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return false;

        user.Role = role;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AssignBranchesAsync(Guid userId, List<Guid> branchIds)
    {
        var user = await _db.Users
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return false;

        // Remove existing associations
        _db.UserBranches.RemoveRange(user.UserBranches);

        // Add new associations
        foreach (var branchId in branchIds)
        {
            _db.UserBranches.Add(new UserBranch
            {
                UserId = userId,
                BranchId = branchId
            });
        }

        await _db.SaveChangesAsync();
        return true;
    }
}
