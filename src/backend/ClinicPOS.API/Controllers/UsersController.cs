using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Services;

namespace ClinicPOS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public class UsersController : ControllerBase
{
    private readonly UserService _userService;

    public UsersController(UserService userService)
    {
        _userService = userService;
    }

    private Guid GetTenantId()
    {
        var claim = User.FindFirst("TenantId")?.Value;
        return Guid.Parse(claim!);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "VALIDATION_ERROR", Message = "Invalid request data" });

        try
        {
            var tenantId = GetTenantId();
            var user = await _userService.CreateAsync(tenantId, request);
            return CreatedAtAction(null, null, user);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse { Error = "INVALID_INPUT", Message = ex.Message });
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key") == true
            || ex.InnerException?.Message.Contains("unique constraint") == true)
        {
            return Conflict(new ErrorResponse
            {
                Error = "DUPLICATE_USERNAME",
                Message = "A user with this username already exists"
            });
        }
    }

    [HttpPut("{id}/role")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignRoleRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "VALIDATION_ERROR", Message = "Invalid request data" });

        try
        {
            var success = await _userService.AssignRoleAsync(id, request.Role);
            if (!success)
                return NotFound(new ErrorResponse { Error = "USER_NOT_FOUND", Message = "User not found" });

            return Ok(new { message = "Role assigned successfully" });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse { Error = "INVALID_ROLE", Message = ex.Message });
        }
    }

    [HttpPost("{id}/branches")]
    public async Task<IActionResult> AssignBranches(Guid id, [FromBody] AssignBranchesRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "VALIDATION_ERROR", Message = "Invalid request data" });

        var success = await _userService.AssignBranchesAsync(id, request.BranchIds);
        if (!success)
            return NotFound(new ErrorResponse { Error = "USER_NOT_FOUND", Message = "User not found" });

        return Ok(new { message = "Branches assigned successfully" });
    }
}
