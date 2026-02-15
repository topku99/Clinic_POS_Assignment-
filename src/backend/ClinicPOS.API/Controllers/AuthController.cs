using Microsoft.AspNetCore.Mvc;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Services;

namespace ClinicPOS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "VALIDATION_ERROR", Message = "Invalid request" });

        var result = await _authService.LoginAsync(request);
        if (result == null)
            return Unauthorized(new ErrorResponse { Error = "INVALID_CREDENTIALS", Message = "Invalid username or password" });

        return Ok(result);
    }
}
