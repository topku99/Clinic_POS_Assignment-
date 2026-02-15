using System.ComponentModel.DataAnnotations;

namespace ClinicPOS.API.Models.DTOs;

// --- Auth ---
public class LoginRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public UserInfo User { get; set; } = null!;
}

public class UserInfo
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public List<BranchInfo> Branches { get; set; } = new();
}

public class BranchInfo
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// --- Patient ---
public class CreatePatientRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 1)]
    public string PhoneNumber { get; set; } = string.Empty;

    public Guid? PrimaryBranchId { get; set; }
}

public class PatientResponse
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
    public Guid? PrimaryBranchId { get; set; }
    public string? PrimaryBranchName { get; set; }
    public DateTime CreatedAt { get; set; }
}

// --- Appointment ---
public class CreateAppointmentRequest
{
    [Required]
    public Guid PatientId { get; set; }

    [Required]
    public Guid BranchId { get; set; }

    [Required]
    public DateTime StartAt { get; set; }
}

public class AppointmentResponse
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

// --- User Management ---
public class CreateUserRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "User"; // Admin, User, Viewer
}

public class AssignRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}

public class AssignBranchesRequest
{
    [Required]
    public List<Guid> BranchIds { get; set; } = new();
}

// --- Dashboard ---
public class DashboardSummaryResponse
{
    public int TotalPatients { get; set; }
    public int TotalAppointments { get; set; }
    public int TodayAppointments { get; set; }
    public List<BranchSummary> BranchSummaries { get; set; } = new();
}

public class BranchSummary
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int PatientCount { get; set; }
    public int AppointmentCount { get; set; }
}

// --- Error ---
public class ErrorResponse
{
    public string Error { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public object? Details { get; set; }
}
