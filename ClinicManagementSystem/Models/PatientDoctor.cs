namespace ClinicManagementSystem.Models;

public class PatientDoctor
{
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    // Financial Tracking Properties
    public decimal AmountPaid { get; set; }
    public int SessionsPurchased { get; set; }

    // Schedule Preference: e.g. "Sat, Tue"
    public string PreferredDays { get; set; } = string.Empty;
}
