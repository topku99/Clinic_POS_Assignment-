using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Models.Entities;

namespace ClinicPOS.API.Data;

public class ClinicDbContext : DbContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ClinicDbContext(DbContextOptions<ClinicDbContext> options, IHttpContextAccessor httpContextAccessor)
        : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    private Guid? GetCurrentTenantId()
    {
        var tenantClaim = _httpContextAccessor.HttpContext?.Items["TenantId"] as string;
        if (Guid.TryParse(tenantClaim, out var tenantId))
            return tenantId;
        return null;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Table names
        modelBuilder.Entity<Tenant>().ToTable("tenants");
        modelBuilder.Entity<Branch>().ToTable("branches");
        modelBuilder.Entity<Patient>().ToTable("patients");
        modelBuilder.Entity<User>().ToTable("users");
        modelBuilder.Entity<UserBranch>().ToTable("user_branches");
        modelBuilder.Entity<Appointment>().ToTable("appointments");

        // --- Tenant ---
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
        });

        // --- Branch ---
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.HasOne(e => e.Tenant).WithMany(t => t.Branches).HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);

            // Global query filter for tenant isolation
            entity.HasQueryFilter(e => GetCurrentTenantId() == null || e.TenantId == GetCurrentTenantId());
        });

        // --- Patient ---
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PhoneNumber).IsRequired().HasMaxLength(20);

            // PhoneNumber unique per Tenant
            entity.HasIndex(e => new { e.TenantId, e.PhoneNumber }).IsUnique();

            entity.HasOne(e => e.Tenant).WithMany(t => t.Patients).HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.PrimaryBranch).WithMany().HasForeignKey(e => e.PrimaryBranchId).OnDelete(DeleteBehavior.SetNull);

            // Global query filter for tenant isolation
            entity.HasQueryFilter(e => GetCurrentTenantId() == null || e.TenantId == GetCurrentTenantId());
        });

        // --- User ---
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Username).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.Role).IsRequired().HasMaxLength(20);

            entity.HasIndex(e => e.Username).IsUnique();

            entity.HasOne(e => e.Tenant).WithMany(t => t.Users).HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);

            // Global query filter for tenant isolation
            entity.HasQueryFilter(e => GetCurrentTenantId() == null || e.TenantId == GetCurrentTenantId());
        });

        // --- UserBranch ---
        modelBuilder.Entity<UserBranch>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.BranchId });

            entity.HasOne(e => e.User).WithMany(u => u.UserBranches).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Branch).WithMany(b => b.UserBranches).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Cascade);
        });

        // --- Appointment ---
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.Id);

            // Prevent duplicate booking: same Tenant + Patient + Branch + StartAt
            entity.HasIndex(e => new { e.TenantId, e.PatientId, e.BranchId, e.StartAt }).IsUnique();

            entity.HasOne(e => e.Tenant).WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Branch).WithMany(b => b.Appointments).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Patient).WithMany(p => p.Appointments).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.Cascade);

            // Global query filter for tenant isolation
            entity.HasQueryFilter(e => GetCurrentTenantId() == null || e.TenantId == GetCurrentTenantId());
        });
    }
}
