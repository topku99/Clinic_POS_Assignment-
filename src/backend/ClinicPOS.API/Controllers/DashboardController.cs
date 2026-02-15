using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Data;
using ClinicPOS.API.Models.DTOs;

namespace ClinicPOS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly ClinicDbContext _db;

    public DashboardController(ClinicDbContext db)
    {
        _db = db;
    }

    private Guid GetTenantId()
    {
        var claim = User.FindFirst("TenantId")?.Value;
        return Guid.Parse(claim!);
    }

    private string GetUserRole() => User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";

    private List<Guid>? GetUserBranchIds()
    {
        if (GetUserRole() == "Admin") return null;
        var claim = User.FindFirst("BranchIds")?.Value;
        if (string.IsNullOrEmpty(claim)) return new List<Guid>();
        return claim.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(Guid.Parse).ToList();
    }

    [HttpGet("summary")]
    [Authorize(Policy = "CanViewPatient")]
    public async Task<IActionResult> GetSummary()
    {
        var tenantId = GetTenantId();
        var userBranchIds = GetUserBranchIds();
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        // Get branches for this tenant (scoped to user's branches if non-Admin)
        var branchQuery = _db.Branches
            .Where(b => b.TenantId == tenantId);

        if (userBranchIds != null && userBranchIds.Count > 0)
            branchQuery = branchQuery.Where(b => userBranchIds.Contains(b.Id));

        var branches = await branchQuery
            .Select(b => new { b.Id, b.Name })
            .ToListAsync();

        var branchIdList = branches.Select(b => b.Id).ToList();

        // Scope counts to user's accessible branches
        var patientQuery = _db.Patients.AsQueryable();
        var appointmentQuery = _db.Appointments.AsQueryable();

        if (userBranchIds != null && userBranchIds.Count > 0)
        {
            patientQuery = patientQuery.Where(p => p.PrimaryBranchId == null || branchIdList.Contains(p.PrimaryBranchId.Value));
            appointmentQuery = appointmentQuery.Where(a => branchIdList.Contains(a.BranchId));
        }

        var totalPatients = await patientQuery.CountAsync();
        var totalAppointments = await appointmentQuery.CountAsync();
        var todayAppointments = await appointmentQuery
            .Where(a => a.StartAt >= today && a.StartAt < tomorrow)
            .CountAsync();

        var branchSummaries = new List<BranchSummary>();
        foreach (var branch in branches)
        {
            var patientCount = await _db.Patients
                .Where(p => p.PrimaryBranchId == branch.Id)
                .CountAsync();

            var appointmentCount = await _db.Appointments
                .Where(a => a.BranchId == branch.Id)
                .CountAsync();

            branchSummaries.Add(new BranchSummary
            {
                BranchId = branch.Id,
                BranchName = branch.Name,
                PatientCount = patientCount,
                AppointmentCount = appointmentCount
            });
        }

        return Ok(new DashboardSummaryResponse
        {
            TotalPatients = totalPatients,
            TotalAppointments = totalAppointments,
            TodayAppointments = todayAppointments,
            BranchSummaries = branchSummaries
        });
    }
}
