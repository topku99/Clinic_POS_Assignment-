using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Models.Entities;

namespace ClinicPOS.API.Data;

public class DataSeeder
{
    private readonly ClinicDbContext _db;
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly ILogger<DataSeeder> _logger;

    // Fixed GUIDs for testability
    // Tenant 1
    public static readonly Guid Tenant1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Branch1AId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");
    public static readonly Guid Branch1BId = Guid.Parse("aaaa2222-2222-2222-2222-222222222222");
    public static readonly Guid AdminUser1Id = Guid.Parse("cccc1111-1111-1111-1111-111111111111");
    public static readonly Guid StaffUser1Id = Guid.Parse("cccc2222-2222-2222-2222-222222222222");
    public static readonly Guid ViewerUser1Id = Guid.Parse("cccc3333-3333-3333-3333-333333333333");

    // Tenant 2
    public static readonly Guid Tenant2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid Branch2AId = Guid.Parse("bbbb1111-1111-1111-1111-111111111111");
    public static readonly Guid Branch2BId = Guid.Parse("bbbb2222-2222-2222-2222-222222222222");
    public static readonly Guid AdminUser2Id = Guid.Parse("dddd1111-1111-1111-1111-111111111111");
    public static readonly Guid StaffUser2Id = Guid.Parse("dddd2222-2222-2222-2222-222222222222");
    public static readonly Guid ViewerUser2Id = Guid.Parse("dddd3333-3333-3333-3333-333333333333");

    public DataSeeder(ClinicDbContext db, ILogger<DataSeeder> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        // Only seed if database is empty
        if (await _db.Tenants.IgnoreQueryFilters().AnyAsync())
        {
            _logger.LogInformation("Database already seeded. Skipping.");
            return;
        }

        _logger.LogInformation("Seeding database...");

        // ===== TENANT 1: Beauty Clinic Bangkok =====
        var tenant1 = new Tenant { Id = Tenant1Id, Name = "Beauty Clinic Bangkok", CreatedAt = DateTime.UtcNow };
        var branch1A = new Branch { Id = Branch1AId, TenantId = Tenant1Id, Name = "Sukhumvit Branch", Address = "123 Sukhumvit Rd, Bangkok", CreatedAt = DateTime.UtcNow };
        var branch1B = new Branch { Id = Branch1BId, TenantId = Tenant1Id, Name = "Silom Branch", Address = "456 Silom Rd, Bangkok", CreatedAt = DateTime.UtcNow };

        var adminUser1 = new User { Id = AdminUser1Id, TenantId = Tenant1Id, Username = "admin", Role = "Admin", CreatedAt = DateTime.UtcNow };
        adminUser1.PasswordHash = _passwordHasher.HashPassword(adminUser1, "admin123");

        var staffUser1 = new User { Id = StaffUser1Id, TenantId = Tenant1Id, Username = "staff", Role = "User", CreatedAt = DateTime.UtcNow };
        staffUser1.PasswordHash = _passwordHasher.HashPassword(staffUser1, "staff123");

        var viewerUser1 = new User { Id = ViewerUser1Id, TenantId = Tenant1Id, Username = "viewer", Role = "Viewer", CreatedAt = DateTime.UtcNow };
        viewerUser1.PasswordHash = _passwordHasher.HashPassword(viewerUser1, "viewer123");

        // ===== TENANT 2: Glow Clinic Chiang Mai =====
        var tenant2 = new Tenant { Id = Tenant2Id, Name = "Glow Clinic Chiang Mai", CreatedAt = DateTime.UtcNow };
        var branch2A = new Branch { Id = Branch2AId, TenantId = Tenant2Id, Name = "Nimman Branch", Address = "789 Nimman Rd, Chiang Mai", CreatedAt = DateTime.UtcNow };
        var branch2B = new Branch { Id = Branch2BId, TenantId = Tenant2Id, Name = "Old City Branch", Address = "101 Ratchadamnoen Rd, Chiang Mai", CreatedAt = DateTime.UtcNow };

        var adminUser2 = new User { Id = AdminUser2Id, TenantId = Tenant2Id, Username = "admin2", Role = "Admin", CreatedAt = DateTime.UtcNow };
        adminUser2.PasswordHash = _passwordHasher.HashPassword(adminUser2, "admin123");

        var staffUser2 = new User { Id = StaffUser2Id, TenantId = Tenant2Id, Username = "staff2", Role = "User", CreatedAt = DateTime.UtcNow };
        staffUser2.PasswordHash = _passwordHasher.HashPassword(staffUser2, "staff123");

        var viewerUser2 = new User { Id = ViewerUser2Id, TenantId = Tenant2Id, Username = "viewer2", Role = "Viewer", CreatedAt = DateTime.UtcNow };
        viewerUser2.PasswordHash = _passwordHasher.HashPassword(viewerUser2, "viewer123");

        // Add entities
        _db.Tenants.AddRange(tenant1, tenant2);
        _db.Branches.AddRange(branch1A, branch1B, branch2A, branch2B);
        _db.Users.AddRange(adminUser1, staffUser1, viewerUser1, adminUser2, staffUser2, viewerUser2);

        // User-Branch associations
        _db.UserBranches.AddRange(
            // Tenant 1
            new UserBranch { UserId = AdminUser1Id, BranchId = Branch1AId },
            new UserBranch { UserId = AdminUser1Id, BranchId = Branch1BId },
            new UserBranch { UserId = StaffUser1Id, BranchId = Branch1AId },
            new UserBranch { UserId = ViewerUser1Id, BranchId = Branch1AId },
            new UserBranch { UserId = ViewerUser1Id, BranchId = Branch1BId },
            // Tenant 2
            new UserBranch { UserId = AdminUser2Id, BranchId = Branch2AId },
            new UserBranch { UserId = AdminUser2Id, BranchId = Branch2BId },
            new UserBranch { UserId = StaffUser2Id, BranchId = Branch2AId },
            new UserBranch { UserId = ViewerUser2Id, BranchId = Branch2AId },
            new UserBranch { UserId = ViewerUser2Id, BranchId = Branch2BId }
        );

        // Sample patients — Tenant 1
        _db.Patients.AddRange(
            new Patient { Id = Guid.NewGuid(), TenantId = Tenant1Id, PrimaryBranchId = Branch1AId, FirstName = "Somchai", LastName = "Jaidee", PhoneNumber = "0812345678", CreatedAt = DateTime.UtcNow },
            new Patient { Id = Guid.NewGuid(), TenantId = Tenant1Id, PrimaryBranchId = Branch1BId, FirstName = "Suda", LastName = "Rakdee", PhoneNumber = "0898765432", CreatedAt = DateTime.UtcNow },
            new Patient { Id = Guid.NewGuid(), TenantId = Tenant1Id, PrimaryBranchId = Branch1AId, FirstName = "Napat", LastName = "Srisuk", PhoneNumber = "0856781234", CreatedAt = DateTime.UtcNow }
        );

        // Sample patients — Tenant 2
        _db.Patients.AddRange(
            new Patient { Id = Guid.NewGuid(), TenantId = Tenant2Id, PrimaryBranchId = Branch2AId, FirstName = "Kanya", LastName = "Chaiyaphum", PhoneNumber = "0811112222", CreatedAt = DateTime.UtcNow },
            new Patient { Id = Guid.NewGuid(), TenantId = Tenant2Id, PrimaryBranchId = Branch2BId, FirstName = "Anong", LastName = "Wongsa", PhoneNumber = "0833334444", CreatedAt = DateTime.UtcNow }
        );

        await _db.SaveChangesAsync();
        _logger.LogInformation("Database seeded successfully with 2 tenants, 4 branches, 6 users, and 5 sample patients.");
    }
}
