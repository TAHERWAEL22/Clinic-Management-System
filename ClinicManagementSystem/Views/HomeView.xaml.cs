using System.Windows.Controls;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace ClinicManagementSystem.Views;

public partial class HomeView : UserControl
{
    private Doctor? _currentUser;

    public HomeView()
    {
        InitializeComponent();
    }

    public void Initialize(Doctor user)
    {
        _currentUser = user;
        WelcomeText.Text = $"Welcome Back, {user.Name}";
        RefreshStatistics();
    }

    public void RefreshStatistics()
    {
        if (_currentUser == null) return;

        try
        {
            using var db = new ClinicDbContext();
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var query = db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow);

            if (_currentUser.Role == "Doctor")
            {
                query = query.Where(a => a.DoctorId == _currentUser.Id);
            }

            var upcoming = query
                .Where(a => a.AppointmentDate >= DateTime.Now)
                .OrderBy(a => a.AppointmentDate)
                .Take(5)
                .ToList();

            UpcomingSessionsGrid.ItemsSource = upcoming;

            // Earnings Logic (Doctor Only)
            if (_currentUser.Role == "Doctor")
            {
                DoctorEarningsSection.Visibility = System.Windows.Visibility.Visible;
                
                // Calculate Current Month Revenue
                var now = DateTime.Now;
                
                // Get the archived value for the current month start
                var monthStartArchive = db.MonthlyEarnings
                    .Where(e => e.DoctorId == _currentUser.Id && e.Month == now.Month && e.Year == now.Year)
                    .OrderBy(e => e.ArchivedAt)
                    .FirstOrDefault();

                decimal startRevenue = monthStartArchive?.TotalAmount ?? 0m;

                // Current Total Revenue
                // SQLite decimal sum fix: use AsEnumerable() for client-side aggregation
                decimal currentTotalRevenue = db.PatientDoctors
                    .Where(pd => pd.DoctorId == _currentUser.Id)
                    .AsEnumerable()
                    .Sum(pd => (decimal?)pd.AmountPaid) ?? 0m;

                // Month Earnings = Current Total - Start of Month Total
                decimal monthEarnings = Math.Max(0, currentTotalRevenue - startRevenue);
                CurrentMonthRevenueText.Text = monthEarnings.ToString("N2") + " ج.م";
            }
            else
            {
                DoctorEarningsSection.Visibility = System.Windows.Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private void ViewEarningsHistory_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_currentUser == null) return;
        var historyWindow = new EarningsHistoryWindow(_currentUser);
        historyWindow.Owner = System.Windows.Window.GetWindow(this);
        historyWindow.ShowDialog();
    }
}
