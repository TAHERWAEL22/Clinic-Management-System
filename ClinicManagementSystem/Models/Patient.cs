using System.Collections.Generic;
using System;

namespace ClinicManagementSystem.Models;

public class Patient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string MedicalNotes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Relationship: A patient has many appointments
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    
    // Relationship: A patient can be assigned to multiple primary doctors (Many-to-Many)
    // Updated to use custom join entity PatientDoctor for financial tracking
    public ICollection<PatientDoctor> PatientDoctorAssignments { get; set; } = new List<PatientDoctor>();
    
    // Helper to access doctors directly (still useful for many read scenarios)
    public ICollection<Doctor> AssignedDoctors { get; set; } = new List<Doctor>();
}
