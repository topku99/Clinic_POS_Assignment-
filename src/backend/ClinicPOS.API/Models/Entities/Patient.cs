namespace ClinicPOS.API.Models.Entities;

public class Patient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? PrimaryBranchId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public Branch? PrimaryBranch { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
