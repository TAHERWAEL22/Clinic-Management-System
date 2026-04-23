using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Data;

public class ClinicDbContext : DbContext
{
    public ClinicDbContext() { }

    public ClinicDbContext(DbContextOptions<ClinicDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<PatientDoctor> PatientDoctors => Set<PatientDoctor>();
    public DbSet<MonthlyEarning> MonthlyEarnings => Set<MonthlyEarning>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlite(ClinicDatabase.GetConnectionString());
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Appointment Configuration
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasOne(a => a.Patient)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Many-to-Many Relationship: Patient <-> Doctor with payload (financials)
        modelBuilder.Entity<PatientDoctor>(entity =>
        {
            entity.HasKey(pd => new { pd.PatientId, pd.DoctorId });

            entity.HasOne(pd => pd.Patient)
                .WithMany(p => p.PatientDoctorAssignments)
                .HasForeignKey(pd => pd.PatientId);

            entity.HasOne(pd => pd.Doctor)
                .WithMany(d => d.PatientDoctorAssignments)
                .HasForeignKey(pd => pd.DoctorId);
        });

        // Configure the indirect many-to-many relationship using the join table
        modelBuilder.Entity<Patient>()
            .HasMany(p => p.AssignedDoctors)
            .WithMany(d => d.AssignedPatients)
            .UsingEntity<PatientDoctor>(
                j => j.HasOne(pd => pd.Doctor).WithMany(d => d.PatientDoctorAssignments).HasForeignKey(pd => pd.DoctorId),
                j => j.HasOne(pd => pd.Patient).WithMany(p => p.PatientDoctorAssignments).HasForeignKey(pd => pd.PatientId),
                j => 
                {
                    j.ToTable("PatientDoctors");
                    j.Property(pd => pd.AmountPaid).HasColumnType("decimal(18,2)");
                    j.Property(pd => pd.SessionsPurchased).HasDefaultValue(0);
                });
    }
}
