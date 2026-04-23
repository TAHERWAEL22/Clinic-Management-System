using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Views;

/// <summary>
/// View for managing individual patient details, clinical history, and session balances.
/// </summary>
public partial class PatientDetailsView : UserControl
{
    private Patient _patient;
    private readonly Doctor _currentUser;

    /// <summary>
    /// Item representation for the financial and session usage data grid.
    /// </summary>
    public class FinancialSummaryItem
    {
        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;
        public decimal AmountPaid { get; set; }
        public int SessionsPurchased { get; set; }
        public int SessionsCompleted { get; set; }
        public int SessionsRemaining { get; set; }
        public string PreferredDays { get; set; } = string.Empty;
        public bool IsLowBalance => SessionsRemaining <= 1;
        public string UsageProgress => $"{SessionsCompleted} / {SessionsPurchased}";
    }

    public PatientDetailsView(Patient patient, Doctor currentUser)
    {
        InitializeComponent();
        _currentUser = currentUser;
        
        try
        {
            using var db = new ClinicDbContext();
            // CRITICAL: Eager Loading to prevent crashes and ensure all relationships are available
            var fullPatient = db.Patients
                .Include(p => p.PatientDoctorAssignments)
                    .ThenInclude(pd => pd.Doctor)
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.Doctor)
                .AsNoTracking()
                .FirstOrDefault(p => p.Id == patient.Id);

            _patient = fullPatient ?? patient;
            
            LoadPatientData();
            LoadDoctorsList();
            LoadAssignedDoctorsUI();
            ApplyRoleBasedSecurity();
            RefreshHistory();
            RefreshFinancials();
            GenerateTimeSlots(DateTime.Today);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing patient profile: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
            _patient = patient;
        }
    }

    /// <summary>
    /// Recalculates financial and usage data for each doctor assigned to this patient.
    /// </summary>
    private void RefreshFinancials()
    {
        try
        {
            using var db = new ClinicDbContext();
            var assignments = db.PatientDoctors
                .Include(pd => pd.Doctor)
                .AsNoTracking()
                .Where(pd => pd.PatientId == _patient.Id)
                .ToList();

            var summary = new List<FinancialSummaryItem>();
            foreach (var assignment in assignments)
            {
                // Count completed sessions for this doctor
                int completedSessions = db.Appointments.AsNoTracking().Count(a => 
                    a.PatientId == _patient.Id && 
                    a.DoctorId == assignment.DoctorId && 
                    a.Status == "Completed");

                // All scheduled/completed count for remaining calculation
                int activeSessions = db.Appointments.AsNoTracking().Count(a => 
                    a.PatientId == _patient.Id && 
                    a.DoctorId == assignment.DoctorId && 
                    (a.Status == "Completed" || a.Status == "Scheduled"));

                summary.Add(new FinancialSummaryItem
                {
                    DoctorId = assignment.DoctorId,
                    Doctor = assignment.Doctor,
                    AmountPaid = assignment.AmountPaid,
                    SessionsPurchased = assignment.SessionsPurchased,
                    SessionsCompleted = completedSessions,
                    SessionsRemaining = Math.Max(0, assignment.SessionsPurchased - activeSessions),
                    PreferredDays = string.IsNullOrEmpty(assignment.PreferredDays) ? "Not Set" : assignment.PreferredDays
                });
            }

            FinancialSummaryGrid.ItemsSource = summary;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading financials: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadPatientData()
    {
        PatientNameInput.Text = _patient.Name;
        PatientPhoneInput.Text = _patient.Phone;
        PatientDobPicker.SelectedDate = _patient.DateOfBirth;
        GeneralMedicalNotesInput.Text = _patient.MedicalNotes;

        RefreshSummary();
    }

    /// <summary>
    /// Refreshes the top-level progress summary including total purchased, attended, and remaining balance.
    /// </summary>
    private void RefreshSummary()
    {
        try
        {
            using var db = new ClinicDbContext();
            
            // 1. Total Sessions Purchased across all assigned doctors
            // SQLite sum fix: use AsEnumerable() for client-side aggregation
            int totalPurchased = db.PatientDoctors
                .AsNoTracking()
                .Where(pd => pd.PatientId == _patient.Id)
                .AsEnumerable()
                .Sum(pd => pd.SessionsPurchased);

            // 2. Sessions Attended (Completed status)
            int totalAttended = db.Appointments
                .AsNoTracking()
                .Count(a => a.PatientId == _patient.Id && a.Status == "Completed");

            // 3. Remaining Balance
            int remaining = Math.Max(0, totalPurchased - totalAttended);

            // Update UI
            TotalPurchasedText.Text = totalPurchased.ToString();
            TotalAttendedText.Text = totalAttended.ToString();
            RemainingBalanceText.Text = remaining.ToString();

            // Progress Bar
            if (totalPurchased > 0)
            {
                double percentage = (double)totalAttended / totalPurchased * 100;
                TreatmentProgressBar.Value = percentage;
                ProgressPercentageText.Text = $"{Math.Round(percentage)}% Completed";
            }
            else
            {
                TreatmentProgressBar.Value = 0;
                ProgressPercentageText.Text = "0% Completed";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error updating summary: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadAssignedDoctorsUI()
    {
        AssignedDoctorsPanel.Children.Clear();
        var assignments = _patient.PatientDoctorAssignments ?? new List<PatientDoctor>();
        foreach (var assignment in assignments)
        {
            var doc = assignment.Doctor;
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(239, 246, 255)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 8, 0),
                BorderBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
                BorderThickness = new Thickness(1)
            };
            border.Child = new TextBlock
            {
                Text = doc.Name,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
                FontWeight = FontWeights.Bold
            };
            AssignedDoctorsPanel.Children.Add(border);
        }
    }

    private void ApplyRoleBasedSecurity()
    {
        // Universal access enabled: All roles can now edit basic info and medical notes
    }

    private void LoadDoctorsList()
    {
        using var db = new ClinicDbContext();
        var doctors = db.Doctors.AsNoTracking().Where(d => d.Role == "Doctor").OrderBy(d => d.Name).ToList();
        
        VisitDoctorComboBox.SelectionChanged += (s, e) => GenerateTimeSlots(DateTime.Today);
        VisitDoctorComboBox.ItemsSource = doctors;
        if (doctors.Any()) VisitDoctorComboBox.SelectedIndex = 0;

        var filterDoctors = new List<Doctor>(doctors);
        filterDoctors.Insert(0, new Doctor { Id = 0, Name = "(All Clinical Team)" });
        HistoryDoctorFilterComboBox.ItemsSource = filterDoctors;
        HistoryDoctorFilterComboBox.SelectedIndex = 0;
    }

    public void RefreshHistory()
    {
        try
        {
            using var db = new ClinicDbContext();
            var query = db.Appointments
                .Include(a => a.Doctor)
                .AsNoTracking()
                .Where(a => a.PatientId == _patient.Id);

            if (HistoryDoctorFilterComboBox?.SelectedItem is Doctor selected && selected.Id > 0)
            {
                query = query.Where(a => a.DoctorId == selected.Id);
            }

            var history = query.OrderByDescending(a => a.AppointmentDate).ToList();
            HistoryDataGrid.ItemsSource = history;

            // Monthly Status Flag
            bool hasSessionThisMonth = history.Any(a => 
                a.AppointmentDate.Month == DateTime.Now.Month && 
                a.AppointmentDate.Year == DateTime.Now.Year);

            MonthlyStatusLabel.Text = hasSessionThisMonth ? "● Monthly Session: COMPLETED" : "○ Monthly Session: PENDING";
            MonthlyStatusLabel.Foreground = new SolidColorBrush(hasSessionThisMonth ? Color.FromRgb(22, 163, 74) : Color.FromRgb(234, 88, 12));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading history: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Dynamically generates 30-minute time slots for booking sessions, 
    /// checking against existing appointments to prevent conflicts.
    /// </summary>
    private void GenerateTimeSlots(DateTime date)
    {
        TimeSlotsPanel.Children.Clear();
        var doctor = VisitDoctorComboBox.SelectedItem as Doctor;
        if (doctor == null) return;

        using var db = new ClinicDbContext();
        var appointments = db.Appointments
            .AsNoTracking()
            .Where(a => a.DoctorId == doctor.Id && a.AppointmentDate.Date == date.Date)
            .ToList();

        // 10 AM to 10 PM
        for (int hour = 10; hour < 22; hour++)
        {
            for (int min = 0; min < 60; min += 30)
            {
                var slot = date.Date.AddHours(hour).AddMinutes(min);
                bool isTaken = appointments.Any(a => 
                    slot < a.AppointmentDate.AddMinutes(a.DurationMinutes) && 
                    slot.AddMinutes(30) > a.AppointmentDate);

                var btn = new Button
                {
                    Content = slot.ToString("HH:mm"),
                    Width = 75, Height = 38, Margin = new Thickness(4),
                    IsEnabled = !isTaken,
                    Tag = slot,
                    Style = (Style)FindResource(isTaken ? "SecondaryButtonStyle" : "PrimaryButtonStyle")
                };

                if (!isTaken)
                {
                    btn.Click += (s, e) => {
                        SelectedTimeText.Text = ((DateTime)((Button)s).Tag).ToString("dd/MM/yyyy HH:mm");
                        SelectedTimeText.Tag = (DateTime)((Button)s).Tag;
                    };
                }
                else
                {
                    btn.Opacity = 0.4;
                    btn.ToolTip = "Slot Occupied";
                }
                TimeSlotsPanel.Children.Add(btn);
            }
        }
    }

    /// <summary>
    /// Saves a new clinical visit or appointment, applying strict balance 
    /// and conflict validation rules.
    /// </summary>
    private void SaveVisit_Click(object sender, RoutedEventArgs e)
    {
        var doctor = VisitDoctorComboBox.SelectedItem as Doctor;
        var startTime = SelectedTimeText.Tag as DateTime?;
        string notes = NotesInput.Text.Trim();
        bool isOnline = IsOnlineCheckBox.IsChecked ?? false;
        string link = MeetingLinkInput.Text.Trim();

        if (doctor == null || startTime == null)
        {
            MessageBox.Show("Please select both a doctor and an available time slot.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_currentUser.Role != "Secretary" && string.IsNullOrEmpty(notes))
        {
            MessageBox.Show("Clinical notes are required for this session.", "Clinical Requirement", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new ClinicDbContext();
            
            // 1. Critical Balance Validation
            var assignment = db.PatientDoctors.FirstOrDefault(pd => pd.PatientId == _patient.Id && pd.DoctorId == doctor.Id);
            if (assignment == null)
            {
                MessageBox.Show("This doctor is not assigned to the patient. Please update the assignment first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int completedCount = db.Appointments.Count(a => 
                a.PatientId == _patient.Id && 
                a.DoctorId == doctor.Id && 
                a.Status == "Completed");

            if (completedCount >= assignment.SessionsPurchased)
            {
                MessageBox.Show($"Balance Alert: This patient has already completed {completedCount} sessions with {doctor.Name} (Purchased: {assignment.SessionsPurchased}).\n\nPlease record a new payment before scheduling further sessions.", 
                    "Insufficient Session Balance", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. Hard-Lock Conflict Validation
            bool doctorBusy = db.Appointments.Any(a => a.DoctorId == doctor.Id && 
                startTime.Value < a.AppointmentDate.AddMinutes(a.DurationMinutes) && 
                startTime.Value.AddMinutes(30) > a.AppointmentDate);

            if (doctorBusy)
            {
                MessageBox.Show("The doctor just received another booking for this slot. Please refresh and try again.", "Rule A: Doctor Conflict", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            bool patientBusy = db.Appointments.Any(a => a.PatientId == _patient.Id && 
                startTime.Value < a.AppointmentDate.AddMinutes(a.DurationMinutes) && 
                startTime.Value.AddMinutes(30) > a.AppointmentDate);

            if (patientBusy)
            {
                MessageBox.Show("This patient already has a session with another doctor during this time.", "Rule B: Patient Conflict", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var appointment = new Appointment
            {
                PatientId = _patient.Id,
                DoctorId = doctor.Id,
                AppointmentDate = startTime.Value,
                DurationMinutes = 30,
                Status = _currentUser.Role == "Secretary" ? "Scheduled" : "Completed",
                Notes = notes,
                IsOnline = isOnline,
                MeetingLink = isOnline ? link : null
            };

            db.Appointments.Add(appointment);
            db.SaveChanges();

            // UI Reset
            NotesInput.Clear();
            MeetingLinkInput.Clear();
            IsOnlineCheckBox.IsChecked = false;
            SelectedTimeText.Text = "None Selected";
            SelectedTimeText.Tag = null;
            
            RefreshHistory();
            RefreshFinancials(); // Refresh usage meter
            RefreshSummary();    // Refresh header summary
            GenerateTimeSlots(DateTime.Today);
            MessageBox.Show("Appointment successfully saved to clinical record.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            
            // Trigger analytics refresh in Dashboard
            (Window.GetWindow(this) as Dashboard)?.RefreshAnalytics();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving record: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void HistoryDoctorFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshHistory();

    /// <summary>
    /// Updates the patient's basic contact and clinical metadata across all roles.
    /// </summary>
    private void SavePatientChanges_Click(object sender, RoutedEventArgs e)
    {
        string name = PatientNameInput.Text.Trim();
        string phone = PatientPhoneInput.Text.Trim();
        DateTime? dob = PatientDobPicker.SelectedDate;
        string notes = GeneralMedicalNotesInput.Text;

        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Patient name cannot be empty.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!dob.HasValue)
        {
            MessageBox.Show("Please select a valid date of birth.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new ClinicDbContext();
            var patient = db.Patients.Find(_patient.Id);
            if (patient != null)
            {
                patient.Name = name;
                patient.Phone = phone;
                patient.DateOfBirth = dob.Value;
                patient.MedicalNotes = notes;

                db.SaveChanges();
                
                // Update local object
                _patient.Name = name;
                _patient.Phone = phone;
                _patient.DateOfBirth = dob.Value;
                _patient.MedicalNotes = notes;

                MessageBox.Show("Patient data updated successfully for all staff.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                
                // Refresh summary in case name changed
                RefreshSummary();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error updating patient: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as Dashboard)?.ShowPatients();
}
