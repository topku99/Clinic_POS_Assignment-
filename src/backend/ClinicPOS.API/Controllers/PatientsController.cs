using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Services;

namespace ClinicPOS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientsController : ControllerBase
{
    private readonly PatientService _patientService;

    public PatientsController(PatientService patientService)
    {
        _patientService = patientService;
    }

    private Guid GetTenantId()
    {
        var claim = User.FindFirst("TenantId")?.Value;
        return Guid.Parse(claim!);
    }

    private string GetUserRole() => User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";

    private List<Guid>? GetUserBranchIds()
    {
        if (GetUserRole() == "Admin") return null; // Admin sees all
        var claim = User.FindFirst("BranchIds")?.Value;
        if (string.IsNullOrEmpty(claim)) return new List<Guid>();
        return claim.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(Guid.Parse).ToList();
    }

    [HttpGet]
    [Authorize(Policy = "CanViewPatient")]
    public async Task<IActionResult> List([FromQuery] Guid? branchId)
    {
        var tenantId = GetTenantId();
        var patients = await _patientService.ListAsync(tenantId, branchId, GetUserBranchIds());
        return Ok(patients);
    }

    [HttpPost]
    [Authorize(Policy = "CanCreatePatient")]
    public async Task<IActionResult> Create([FromBody] CreatePatientRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "VALIDATION_ERROR", Message = "Invalid request data", Details = ModelState });

        try
        {
            var tenantId = GetTenantId();
            var patient = await _patientService.CreateAsync(tenantId, request);
            return CreatedAtAction(nameof(List), null, patient);
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_patients_TenantId_PhoneNumber") == true
            || ex.InnerException?.Message.Contains("duplicate key") == true
            || ex.InnerException?.Message.Contains("unique constraint") == true)
        {
            return Conflict(new ErrorResponse
            {
                Error = "DUPLICATE_PHONE",
                Message = "A patient with this phone number already exists in this tenant"
            });
        }
    }
}
