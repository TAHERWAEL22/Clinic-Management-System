using System;

namespace ClinicManagementSystem.Models;

public class MonthlyEarning
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime ArchivedAt { get; set; } = DateTime.Now;
}
