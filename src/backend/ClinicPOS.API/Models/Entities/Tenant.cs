namespace ClinicPOS.API.Models.Entities;

public class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<Patient> Patients { get; set; } = new List<Patient>();
    public ICollection<User> Users { get; set; } = new List<User>();
}
