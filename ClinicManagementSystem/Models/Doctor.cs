using System.Collections.Generic;

namespace ClinicManagementSystem.Models;

public class Doctor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Doctor"; // Admin, Doctor, Secretary
    public string Specialization { get; set; } = string.Empty;

    // Relationship: A doctor has many appointments
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    // Relationship: A doctor can have multiple assigned patients (Many-to-Many)
    // Updated to use custom join entity PatientDoctor for financial tracking
    public ICollection<PatientDoctor> PatientDoctorAssignments { get; set; } = new List<PatientDoctor>();
    
    // Helper to access patients directly
    public ICollection<Patient> AssignedPatients { get; set; } = new List<Patient>();
}
