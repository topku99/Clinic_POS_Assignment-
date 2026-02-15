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
public class AppointmentsController : ControllerBase
{
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(AppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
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

    [HttpGet]
    [Authorize(Policy = "CanViewPatient")]
    public async Task<IActionResult> List([FromQuery] Guid? branchId)
    {
        var tenantId = GetTenantId();
        var appointments = await _appointmentService.ListAsync(tenantId, branchId, GetUserBranchIds());
        return Ok(appointments);
    }

    [HttpPost]
    [Authorize(Policy = "CanCreateAppointment")]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "VALIDATION_ERROR", Message = "Invalid request data" });

        try
        {
            var tenantId = GetTenantId();
            var appointment = await _appointmentService.CreateAsync(tenantId, request);
            return CreatedAtAction(nameof(List), null, appointment);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse { Error = "INVALID_REFERENCE", Message = ex.Message });
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key") == true
            || ex.InnerException?.Message.Contains("unique constraint") == true)
        {
            return Conflict(new ErrorResponse
            {
                Error = "DUPLICATE_APPOINTMENT",
                Message = "An appointment already exists for this patient at the same time and branch"
            });
        }
    }
}
