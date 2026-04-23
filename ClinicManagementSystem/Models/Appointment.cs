using System;

namespace ClinicManagementSystem.Models;

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DateTime AppointmentDate { get; set; }
    public int DurationMinutes { get; set; } = 30; // Default 30 mins
    
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    
    public bool IsOnline { get; set; }
    public string? MeetingLink { get; set; }
}
