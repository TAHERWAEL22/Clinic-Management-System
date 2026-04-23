using System.Windows;
using ClinicManagementSystem.Views;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Windows.Controls;
using System.Collections.ObjectModel;
using System.Collections.Generic;

namespace ClinicManagementSystem;

/// <summary>
/// Main dashboard providing role-based access to clinic operations, analytics, and navigation.
/// </summary>
public partial class Dashboard : Window
{
    /// <summary>
    /// Data Transfer Object for aggregating doctor performance metrics in the Admin view.
    /// </summary>
    public class DoctorPerformanceSummary
    {
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public decimal TotalRevenue { get; set; }
        public decimal CurrentMonthRevenue { get; set; }
        public decimal YearToDateRevenue { get; set; }
        public int ActivePatients { get; set; }
        public int CompletedSessions { get; set; }
    }

    private readonly HomeView _homeView = new();
    private readonly PatientsView _patientsView = new();
    private readonly AppointmentsView _appointmentsView = new();

    public Doctor CurrentUser { get; private set; }
    public ObservableCollection<DoctorPerformanceSummary> PerformanceSummary { get; set; } = new();

    public Dashboard(Doctor user)
    {
        InitializeComponent();
        CurrentUser = user;
        
        // Archiving Logic: Check for month/year transition on login
        ArchiveEarningsIfNewMonth();

        // Initialize subviews with user context
        _homeView.Initialize(user);
        _patientsView.Initialize(user);
        _appointmentsView.Initialize(user);
        
        ApplySecurityRestrictions();
        RefreshAnalytics();
        
        MainContentHost.Content = _homeView;
        SetSidebarActive(NavHomeButton);
        
        this.Title = $"Clinic Suite - {CurrentUser.Name} ({CurrentUser.Role})";
    }

    /// <summary>
    /// Automates monthly revenue archiving by snapshotting the current cumulative revenue 
    /// for each doctor at the start of a new month.
    /// </summary>
    private void ArchiveEarningsIfNewMonth()
    {
        try
        {
            using var db = new ClinicDbContext();
            var now = DateTime.Now;
            var currentMonth = now.Month;
            var currentYear = now.Year;

            // Check if we need to archive for any doctor
            var doctors = db.Doctors.AsNoTracking().Where(d => d.Role == "Doctor").ToList();
            bool changesMade = false;

            foreach (var doc in doctors)
            {
                // Find last archived earning for this doctor
                var lastArchive = db.MonthlyEarnings
                    .AsNoTracking()
                    .Where(e => e.DoctorId == doc.Id)
                    .OrderByDescending(e => e.Year)
                    .ThenByDescending(e => e.Month)
                    .FirstOrDefault();

                // If no archive exists or it's from a previous month/year
                if (lastArchive == null || lastArchive.Month != currentMonth || lastArchive.Year != currentYear)
                {
                    if (lastArchive != null)
                    {
                        // Calculate total revenue for that doctor up to now
                        // SQLite decimal sum fix: use AsEnumerable() for client-side aggregation
                        decimal totalRevenue = db.PatientDoctors
                            .AsNoTracking()
                            .Where(pd => pd.DoctorId == doc.Id)
                            .AsEnumerable()
                            .Sum(pd => (decimal?)pd.AmountPaid) ?? 0m;

                        // Create new archive entry for the NEW month
                        db.MonthlyEarnings.Add(new MonthlyEarning
                        {
                            DoctorId = doc.Id,
                            Month = currentMonth,
                            Year = currentYear,
                            TotalAmount = totalRevenue, // Snapshot of cumulative revenue
                            ArchivedAt = now
                        });
                        changesMade = true;
                    }
                    else
                    {
                        // First time archiving: start with 0 baseline
                        db.MonthlyEarnings.Add(new MonthlyEarning
                        {
                            DoctorId = doc.Id,
                            Month = currentMonth,
                            Year = currentYear,
                            TotalAmount = 0m,
                            ArchivedAt = now
                        });
                        changesMade = true;
                    }
                }
            }

            if (changesMade) db.SaveChanges();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Archiving Error: {ex.Message}");
        }
    }

    private void ApplySecurityRestrictions()
    {
        if (CurrentUser.Role == "Secretary")
        {
            // Future: Hide specific administrative modules
        }
    }

    /// <summary>
    /// Recalculates and refreshes all dashboard analytics including patient counts, 
    /// daily appointment statuses, and clinic-wide financial performance.
    /// </summary>
    public void RefreshAnalytics()
    {
        try
        {
            using var db = new ClinicDbContext();
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var now = DateTime.Now;

            // 1. Calculate Total Patients
            int totalPatients;
            if (CurrentUser.Role == "Doctor")
            {
                totalPatients = db.Patients.AsNoTracking().Count(p => p.AssignedDoctors.Any(d => d.Id == CurrentUser.Id));
            }
            else
            {
                totalPatients = db.Patients.AsNoTracking().Count();
            }

            // 2. Calculate Today's Appointments
            var todayQuery = db.Appointments.AsNoTracking().Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow);
            if (CurrentUser.Role == "Doctor")
            {
                todayQuery = todayQuery.Where(a => a.DoctorId == CurrentUser.Id);
            }

            int todayTotal = todayQuery.Count();
            int pending = todayQuery.Count(a => a.Status == "Scheduled");
            int completed = todayQuery.Count(a => a.Status == "Completed");

            // Update Top Cards
            TotalPatientsText.Text = totalPatients.ToString();
            TodayTotalText.Text = todayTotal.ToString();
            PendingCountText.Text = pending.ToString();
            CompletedCountText.Text = completed.ToString();

            // 3. Admin Super-Financial Analytics (Only for Admin)
            if (CurrentUser.Role == "Admin")
            {
                AdminPerformanceSection.Visibility = Visibility.Visible;
                PerformanceSummary.Clear();
                
                var doctors = db.Doctors.AsNoTracking().Where(d => d.Role == "Doctor").OrderBy(d => d.Name).ToList();
                decimal totalClinicMonthRevenue = 0;
                decimal totalClinicYearRevenue = 0;

                foreach (var doc in doctors)
                {
                    // Total Revenue: Sum of all payments ever made to this doctor
                    // SQLite decimal sum fix: use AsEnumerable() for client-side aggregation
                    decimal totalRevenue = db.PatientDoctors
                        .AsNoTracking()
                        .Where(pd => pd.DoctorId == doc.Id)
                        .AsEnumerable()
                        .Sum(pd => (decimal?)pd.AmountPaid) ?? 0m;

                    // Current Month Revenue logic: Total - Baseline at month start
                    var monthStartArchive = db.MonthlyEarnings
                        .AsNoTracking()
                        .Where(e => e.DoctorId == doc.Id && e.Month == now.Month && e.Year == now.Year)
                        .OrderBy(e => e.ArchivedAt)
                        .FirstOrDefault();
                    
                    decimal startMonthTotal = monthStartArchive?.TotalAmount ?? 0m;
                    decimal currentMonthRevenue = Math.Max(0, totalRevenue - startMonthTotal);

                    // Year to Date Revenue logic: Total - Baseline at year start
                    var yearStartArchive = db.MonthlyEarnings
                        .AsNoTracking()
                        .Where(e => e.DoctorId == doc.Id && e.Month == 1 && e.Year == now.Year)
                        .OrderBy(e => e.ArchivedAt)
                        .FirstOrDefault();
                    
                    decimal startYearTotal = yearStartArchive?.TotalAmount ?? 0m;
                    decimal ytdRevenue = Math.Max(0, totalRevenue - startYearTotal);

                    // Patient Count
                    int patients = db.PatientDoctors
                        .AsNoTracking()
                        .Where(pd => pd.DoctorId == doc.Id)
                        .Select(pd => pd.PatientId)
                        .Distinct()
                        .Count();

                    // Completed Sessions
                    int completedSessions = db.Appointments
                        .AsNoTracking()
                        .Count(a => a.DoctorId == doc.Id && a.Status == "Completed");

                    PerformanceSummary.Add(new DoctorPerformanceSummary
                    {
                        DoctorId = doc.Id,
                        DoctorName = doc.Name,
                        TotalRevenue = totalRevenue,
                        CurrentMonthRevenue = currentMonthRevenue,
                        YearToDateRevenue = ytdRevenue,
                        ActivePatients = patients,
                        CompletedSessions = completedSessions
                    });

                    totalClinicMonthRevenue += currentMonthRevenue;
                    totalClinicYearRevenue += ytdRevenue;
                }

                // Explicitly refresh DataGrid source to show all doctors including those with 0 EGP
                DoctorPerformanceGrid.ItemsSource = null;
                DoctorPerformanceGrid.ItemsSource = PerformanceSummary.OrderByDescending(p => p.CurrentMonthRevenue).ToList();
                
                ClinicMonthRevenueText.Text = totalClinicMonthRevenue.ToString("N2") + " ج.م";
                ClinicYearRevenueText.Text = totalClinicYearRevenue.ToString("N2") + " ج.م";
            }
            else
            {
                AdminPerformanceSection.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error updating analytics: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ViewDoctorArchive_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is DoctorPerformanceSummary summary)
        {
            using var db = new ClinicDbContext();
            var doctor = db.Doctors.AsNoTracking().FirstOrDefault(d => d.Id == summary.DoctorId);
            if (doctor != null)
            {
                var historyWindow = new EarningsHistoryWindow(doctor);
                historyWindow.Owner = this;
                historyWindow.ShowDialog();
            }
        }
    }

    public void ShowPatientDetails(Patient patient)
    {
        var detailsView = new PatientDetailsView(patient, CurrentUser);
        MainContentHost.Content = detailsView;
        SetSidebarActive(NavPatientsButton);
        RefreshAnalytics();
    }

    public void ShowPatients()
    {
        MainContentHost.Content = _patientsView;
        _patientsView.RefreshList();
        SetSidebarActive(NavPatientsButton);
        RefreshAnalytics();
    }

    public void ShowAppointments()
    {
        MainContentHost.Content = _appointmentsView;
        _appointmentsView.RefreshList();
        SetSidebarActive(NavAppointmentsButton);
        RefreshAnalytics();
    }

    private void NavHome_Click(object sender, RoutedEventArgs e)
    {
        MainContentHost.Content = _homeView;
        _homeView.RefreshStatistics();
        SetSidebarActive(NavHomeButton);
        RefreshAnalytics();
    }

    private void NavPatients_Click(object sender, RoutedEventArgs e) => ShowPatients();

    private void NavAppointments_Click(object sender, RoutedEventArgs e) => ShowAppointments();

    private void SetSidebarActive(Button activeBtn)
    {
        var activeStyle = (Style)FindResource("SidebarNavItemActive");
        var normalStyle = (Style)FindResource("SidebarNavButtonBase");
        
        NavHomeButton.Style = normalStyle;
        NavPatientsButton.Style = normalStyle;
        NavAppointmentsButton.Style = normalStyle;

        if (activeBtn != null) activeBtn.Style = activeStyle;
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        var login = new MainWindow();
        login.Show();
        this.Close();
    }
}
