using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Collections.Generic;

namespace ClinicManagementSystem.Data;

public static class DbInitializer
{
    public static void SeedIfEmpty(ClinicDbContext db)
    {
        try 
        {
            db.Database.EnsureCreated();
            // Schema Validation: Check for MedicalNotes column in Patients table
            db.Database.ExecuteSqlRaw("SELECT MedicalNotes FROM Patients LIMIT 1");
            // Schema Validation: Check for MonthlyEarnings table
            db.Database.ExecuteSqlRaw("SELECT 1 FROM MonthlyEarnings LIMIT 1");
        } 
        catch 
        {
            // Auto-fix: Schema mismatch detected, recreating database
            db.Database.EnsureDeleted();
            db.Database.EnsureCreated();
        }

        // 1. Seed Doctors & Staff
        var staffToSeed = new List<Doctor>
        {
            new Doctor { Name = "Dr. Ahmed", Email = "ahmed@clinic.com", PasswordHash = "password", Role = "Doctor", Specialization = "Psychiatrist" },
            new Doctor { Name = "Dr. Sarah", Email = "sarah@clinic.com", PasswordHash = "password", Role = "Doctor", Specialization = "Clinical Psychologist" },
            new Doctor { Name = "Dr. Mahmoud", Email = "mahmoud@clinic.com", PasswordHash = "password", Role = "Doctor", Specialization = "Neurologist" },
            new Doctor { Name = "Secretary Sarah", Email = "secretary@clinic.com", PasswordHash = "password", Role = "Secretary", Specialization = "Receptionist" },
            new Doctor { Name = "Secretary Layla", Email = "layla@clinic.com", PasswordHash = "password", Role = "Secretary", Specialization = "Receptionist" },
            new Doctor { Name = "Clinic Administrator", Email = "admin@clinic.com", PasswordHash = "admin123", Role = "Admin", Specialization = "System Administrator" }
        };

        bool staffAdded = false;
        foreach (var member in staffToSeed)
        {
            if (!db.Doctors.Any(d => d.Email == member.Email))
            {
                db.Doctors.Add(member);
                staffAdded = true;
            }
        }
        
        if (staffAdded) db.SaveChanges();

        // If we already have patients, don't seed more
        if (db.Patients.Any()) return;

        // 2. Seed Patients
        var patients = new[]
        {
            new Patient { Name = "Amina Hassan", Phone = "+1 555-0101", Gender = "Female", DateOfBirth = new DateTime(1992, 3, 15), CreatedAt = DateTime.Now.AddDays(-45) },
            new Patient { Name = "James Chen", Phone = "+1 555-0102", Gender = "Male", DateOfBirth = new DateTime(1988, 7, 22), CreatedAt = DateTime.Now.AddDays(-40) }
        };
        db.Patients.AddRange(patients);
        db.SaveChanges();

        // 3. Setup Initial Assignments with Financial and Schedule Data
        var drAhmed = db.Doctors.First(d => d.Email == "ahmed@clinic.com");
        var drSarah = db.Doctors.First(d => d.Email == "sarah@clinic.com");
        var drMahmoud = db.Doctors.First(d => d.Email == "mahmoud@clinic.com");

        db.PatientDoctors.AddRange(
            new PatientDoctor { PatientId = patients[0].Id, DoctorId = drAhmed.Id, AmountPaid = 500.00m, SessionsPurchased = 10, PreferredDays = "Sat, Tue" },
            new PatientDoctor { PatientId = patients[0].Id, DoctorId = drSarah.Id, AmountPaid = 300.00m, SessionsPurchased = 5, PreferredDays = "Mon" },
            new PatientDoctor { PatientId = patients[1].Id, DoctorId = drSarah.Id, AmountPaid = 600.00m, SessionsPurchased = 12, PreferredDays = "Sun, Wed" },
            new PatientDoctor { PatientId = patients[1].Id, DoctorId = drMahmoud.Id, AmountPaid = 1000.00m, SessionsPurchased = 20, PreferredDays = "Thu" }
        );
        db.SaveChanges();

        // 4. Seed Initial Appointments
        var today = DateTime.Today;
        db.Appointments.AddRange(
            new Appointment { PatientId = patients[0].Id, DoctorId = drAhmed.Id, AppointmentDate = today.AddHours(10), DurationMinutes = 30, Status = "Completed", Notes = "Initial intake session", IsOnline = false },
            new Appointment { PatientId = patients[1].Id, DoctorId = drSarah.Id, AppointmentDate = today.AddHours(11), DurationMinutes = 30, Status = "Scheduled", Notes = "Follow-up", IsOnline = true, MeetingLink = "https://zoom.us/j/123456789" }
        );
        db.SaveChanges();
    }
}
