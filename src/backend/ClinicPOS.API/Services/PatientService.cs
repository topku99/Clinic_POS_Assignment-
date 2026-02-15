using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Data;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Models.Entities;

namespace ClinicPOS.API.Services;

public class PatientService
{
    private readonly ClinicDbContext _db;
    private readonly CacheService _cache;

    public PatientService(ClinicDbContext db, CacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<PatientResponse>> ListAsync(Guid tenantId, Guid? branchId, List<Guid>? userBranchIds = null)
    {
        // Only use cache for unscoped queries (admin). Branch-scoped queries bypass cache.
        if (userBranchIds == null)
        {
            var cached = await _cache.GetCachedPatientsAsync(tenantId, branchId);
            if (cached != null) return cached;
        }

        var query = _db.Patients
            .Include(p => p.PrimaryBranch)
            .AsQueryable();

        // Server-side branch enforcement for non-Admin users
        if (userBranchIds != null && userBranchIds.Count > 0)
        {
            if (branchId.HasValue)
            {
                // Validate that the requested branch is in user's assigned branches
                if (!userBranchIds.Contains(branchId.Value))
                    return new List<PatientResponse>(); // User doesn't have access to this branch
            }
            query = query.Where(p => p.PrimaryBranchId.HasValue && userBranchIds.Contains(p.PrimaryBranchId.Value));
        }

        if (branchId.HasValue)
            query = query.Where(p => p.PrimaryBranchId == branchId.Value);

        var patients = await query
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PatientResponse
            {
                Id = p.Id,
                FirstName = p.FirstName,
                LastName = p.LastName,
                PhoneNumber = p.PhoneNumber,
                TenantId = p.TenantId,
                PrimaryBranchId = p.PrimaryBranchId,
                PrimaryBranchName = p.PrimaryBranch != null ? p.PrimaryBranch.Name : null,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        // Cache the result
        await _cache.SetCachedPatientsAsync(tenantId, branchId, patients);

        return patients;
    }

    public async Task<PatientResponse> CreateAsync(Guid tenantId, CreatePatientRequest request)
    {
        var patient = new Patient
        {
            TenantId = tenantId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            PrimaryBranchId = request.PrimaryBranchId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Patients.Add(patient);
        await _db.SaveChangesAsync(); // Will throw on unique constraint violation

        // Invalidate cache
        await _cache.InvalidatePatientCacheAsync(tenantId);

        // Load branch name for response
        string? branchName = null;
        if (patient.PrimaryBranchId.HasValue)
        {
            branchName = await _db.Branches
                .Where(b => b.Id == patient.PrimaryBranchId.Value)
                .Select(b => b.Name)
                .FirstOrDefaultAsync();
        }

        return new PatientResponse
        {
            Id = patient.Id,
            FirstName = patient.FirstName,
            LastName = patient.LastName,
            PhoneNumber = patient.PhoneNumber,
            TenantId = patient.TenantId,
            PrimaryBranchId = patient.PrimaryBranchId,
            PrimaryBranchName = branchName,
            CreatedAt = patient.CreatedAt
        };
    }
}
