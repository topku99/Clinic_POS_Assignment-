using Microsoft.EntityFrameworkCore;
using ClinicPOS.API.Data;
using ClinicPOS.API.Models.DTOs;
using ClinicPOS.API.Models.Entities;

namespace ClinicPOS.API.Services;

public class AppointmentService
{
    private readonly ClinicDbContext _db;
    private readonly RabbitMqService _rabbitMq;

    public AppointmentService(ClinicDbContext db, RabbitMqService rabbitMq)
    {
        _db = db;
        _rabbitMq = rabbitMq;
    }

    public async Task<List<AppointmentResponse>> ListAsync(Guid tenantId, Guid? branchId, List<Guid>? userBranchIds = null)
    {
        var query = _db.Appointments
            .Include(a => a.Branch)
            .Include(a => a.Patient)
            .AsQueryable();

        // Server-side branch enforcement for non-Admin users
        if (userBranchIds != null && userBranchIds.Count > 0)
        {
            if (branchId.HasValue && !userBranchIds.Contains(branchId.Value))
                return new List<AppointmentResponse>();
            query = query.Where(a => userBranchIds.Contains(a.BranchId));
        }

        if (branchId.HasValue)
            query = query.Where(a => a.BranchId == branchId.Value);

        return await query
            .OrderByDescending(a => a.StartAt)
            .Select(a => new AppointmentResponse
            {
                Id = a.Id,
                TenantId = a.TenantId,
                BranchId = a.BranchId,
                BranchName = a.Branch.Name,
                PatientId = a.PatientId,
                PatientName = a.Patient.FirstName + " " + a.Patient.LastName,
                StartAt = a.StartAt,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<AppointmentResponse> CreateAsync(Guid tenantId, CreateAppointmentRequest request)
    {
        // Validate patient belongs to this tenant (auto-filtered by DbContext)
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.Id == request.PatientId);
        if (patient == null)
            throw new ArgumentException("Patient not found in this tenant");

        // Validate branch belongs to this tenant (auto-filtered by DbContext)
        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId);
        if (branch == null)
            throw new ArgumentException("Branch not found in this tenant");

        var appointment = new Appointment
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            PatientId = request.PatientId,
            StartAt = request.StartAt,
            CreatedAt = DateTime.UtcNow
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync(); // Throws on duplicate (unique constraint)

        // Publish event to RabbitMQ
        _rabbitMq.PublishEvent("appointment.created", new
        {
            EventType = "appointment.created",
            TenantId = tenantId,
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            BranchId = appointment.BranchId,
            StartAt = appointment.StartAt,
            OccurredAt = DateTime.UtcNow
        });

        return new AppointmentResponse
        {
            Id = appointment.Id,
            TenantId = appointment.TenantId,
            BranchId = appointment.BranchId,
            BranchName = branch.Name,
            PatientId = appointment.PatientId,
            PatientName = patient.FirstName + " " + patient.LastName,
            StartAt = appointment.StartAt,
            CreatedAt = appointment.CreatedAt
        };
    }
}
