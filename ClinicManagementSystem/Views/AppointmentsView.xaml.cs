using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Input;
using System.Globalization;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Views;

/// <summary>
/// Provides a comprehensive scheduling interface including a searchable list of appointments 
/// and a weekly visual calendar grid.
/// </summary>
public partial class AppointmentsView : UserControl
{
    private List<Appointment> _appointments = new();
    private Doctor? _currentUser;
    private DateTime _currentWeekStart;
    private readonly Dictionary<int, Brush> _doctorColors = new();
    private readonly Color[] _softColors = new[]
    {
        Color.FromRgb(219, 234, 254), // Blue
        Color.FromRgb(220, 252, 231), // Green
        Color.FromRgb(254, 243, 199), // Yellow
        Color.FromRgb(255, 228, 230), // Rose
        Color.FromRgb(243, 232, 255), // Purple
        Color.FromRgb(255, 237, 213), // Orange
        Color.FromRgb(224, 242, 254), // Cyan
    };

    public AppointmentsView()
    {
        InitializeComponent();
        ScheduleDatePicker.SelectedDate = DateTime.Today;
        _currentWeekStart = GetStartOfWeek(DateTime.Today);
        InitializeCalendarGrid();
    }

    /// <summary>
    /// Initializes the view with the current user context and refreshes data.
    /// </summary>
    public void Initialize(Doctor user)
    {
        _currentUser = user;
        LoadDoctorsFilter();
        RefreshList();
        RefreshCalendar();
    }

    private DateTime GetStartOfWeek(DateTime date)
    {
        // Saturday is start of week
        int diff = (7 + (date.DayOfWeek - DayOfWeek.Saturday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }

    /// <summary>
    /// Dynamically constructs the visual grid for the weekly calendar (Saturday-Friday).
    /// </summary>
    private void InitializeCalendarGrid()
    {
        WeeklyGrid.RowDefinitions.Clear();
        // Header Row for Days
        WeeklyGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
        
        // Time Rows (10 AM to 10 PM, 30 min intervals)
        for (int i = 0; i < 24; i++) // 12 hours * 2
        {
            WeeklyGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(60) });
        }

        // Add Day Headers (Sat-Fri)
        string[] days = { "Sat", "Sun", "Mon", "Tue", "Wed", "Thu", "Fri" };
        for (int i = 0; i < 7; i++)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                BorderThickness = new Thickness(0, 0, 1, 1)
            };
            var text = new TextBlock
            {
                Text = days[i],
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            border.Child = text;
            Grid.SetColumn(border, i + 1);
            Grid.SetRow(border, 0);
            WeeklyGrid.Children.Add(border);
        }

        // Add Time Labels
        for (int i = 0; i < 24; i++)
        {
            var hour = 10 + (i / 2);
            var min = (i % 2) * 30;
            var timeText = new TextBlock
            {
                Text = $"{hour:D2}:{min:00}",
                FontSize = 11,
                Foreground = (Brush)FindResource("TextMutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 5, 0, 0)
            };
            Grid.SetColumn(timeText, 0);
            Grid.SetRow(timeText, i + 1);
            WeeklyGrid.Children.Add(timeText);

            // Add background grid lines for each cell
            for (int col = 1; col <= 7; col++)
            {
                var cell = new Border
                {
                    BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Background = Brushes.Transparent
                };
                Grid.SetColumn(cell, col);
                Grid.SetRow(cell, i + 1);
                WeeklyGrid.Children.Add(cell);
            }
        }
    }

    /// <summary>
    /// Re-renders all appointment blocks in the weekly grid for the selected week.
    /// Highlights over-limit patients in red.
    /// </summary>
    private void RefreshCalendar()
    {
        if (WeeklyGrid == null) return;

        try
        {
            // Clear previous appointment blocks (keep headers and grid lines)
            var toRemove = WeeklyGrid.Children.OfType<Button>().ToList();
            foreach (var item in toRemove) WeeklyGrid.Children.Remove(item);

            CurrentWeekText.Text = $"{_currentWeekStart:dd MMM} - {_currentWeekStart.AddDays(6):dd MMM, yyyy}";

            using var db = new ClinicDbContext();
            var weekEnd = _currentWeekStart.AddDays(7);
            
            var query = db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .AsNoTracking()
                .Where(a => a.AppointmentDate >= _currentWeekStart && a.AppointmentDate < weekEnd);

            if (_currentUser?.Role == "Doctor")
            {
                query = query.Where(a => a.DoctorId == _currentUser.Id);
            }

            var appointments = query.ToList();
            var doctors = appointments.Select(a => a.DoctorId).Distinct().ToList();
            
            // Fetch patient-doctor assignments to check session limits
            var patientIds = appointments.Select(a => a.PatientId).Distinct().ToList();
            var assignments = db.PatientDoctors
                .AsNoTracking()
                .Where(pd => patientIds.Contains(pd.PatientId))
                .ToList();

            // Assign colors to doctors
            int colorIdx = 0;
            foreach (var docId in doctors)
            {
                if (!_doctorColors.ContainsKey(docId))
                {
                    _doctorColors[docId] = new SolidColorBrush(_softColors[colorIdx % _softColors.Length]);
                    colorIdx++;
                }
            }

            foreach (var app in appointments)
            {
                // Check if patient is over limit for this doctor
                var assignment = assignments.FirstOrDefault(pd => pd.PatientId == app.PatientId && pd.DoctorId == app.DoctorId);
                bool isOverLimit = false;
                if (assignment != null)
                {
                    int completedCount = db.Appointments.AsNoTracking().Count(a => 
                        a.PatientId == app.PatientId && 
                        a.DoctorId == app.DoctorId && 
                        a.Status == "Completed");
                    isOverLimit = completedCount >= assignment.SessionsPurchased;
                }

                int dayCol = (7 + (app.AppointmentDate.DayOfWeek - DayOfWeek.Saturday)) % 7 + 1;
                int startRow = (app.AppointmentDate.Hour - 10) * 2 + (app.AppointmentDate.Minute / 30) + 1;
                int rowSpan = Math.Max(1, app.DurationMinutes / 30);

                if (startRow < 1 || startRow > 24) continue;

                var btn = new Button
                {
                    Margin = new Thickness(2),
                    Padding = new Thickness(5),
                    Background = _doctorColors[app.DoctorId],
                    BorderBrush = new SolidColorBrush(Color.FromArgb(50, 0, 0, 0)),
                    BorderThickness = new Thickness(1),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Top,
                    DataContext = app,
                    Cursor = Cursors.Hand
                };

                // Create content for the button
                var stack = new StackPanel();
                stack.Children.Add(new TextBlock 
                { 
                    Text = app.Patient.Name, 
                    FontWeight = FontWeights.Bold, 
                    FontSize = 11, 
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = isOverLimit ? new SolidColorBrush(Color.FromRgb(220, 38, 38)) : Brushes.Black // RED if over limit
                });
                if (_currentUser?.Role != "Doctor")
                {
                    stack.Children.Add(new TextBlock 
                    { 
                        Text = $"with {app.Doctor.Name}", 
                        FontSize = 9, 
                        Foreground = Brushes.DimGray 
                    });
                }
                btn.Content = stack;
                btn.Click += AppointmentBlock_Click;

                // Rounded corners via template
                btn.Template = (ControlTemplate)FindResource("CalendarBlockTemplate");

                Grid.SetColumn(btn, dayCol);
                Grid.SetRow(btn, startRow);
                Grid.SetRowSpan(btn, rowSpan);
                WeeklyGrid.Children.Add(btn);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading weekly view: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AppointmentBlock_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is Appointment app)
        {
            var dashboard = Window.GetWindow(this) as Dashboard;
            dashboard?.ShowPatientDetails(app.Patient);
        }
    }

    private void PrevWeek_Click(object sender, RoutedEventArgs e)
    {
        _currentWeekStart = _currentWeekStart.AddDays(-7);
        RefreshCalendar();
    }

    private void NextWeek_Click(object sender, RoutedEventArgs e)
    {
        _currentWeekStart = _currentWeekStart.AddDays(7);
        RefreshCalendar();
    }

    private void LoadDoctorsFilter()
    {
        try
        {
            using var db = new ClinicDbContext();
            var doctors = db.Doctors.AsNoTracking()
                .Where(d => d.Role == "Doctor")
                .OrderBy(d => d.Name)
                .ToList();
            
            doctors.Insert(0, new Doctor { Id = 0, Name = "(All Doctors)" });
            
            DoctorFilterComboBox.ItemsSource = doctors;
            DoctorFilterComboBox.SelectedIndex = 0;

            if (_currentUser?.Role == "Doctor")
            {
                DoctorFilterLabel.Visibility = Visibility.Collapsed;
                DoctorFilterComboBox.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading staff filters: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Refreshes the searchable list of appointments based on current filters and search query.
    /// </summary>
    public void RefreshList()
    {
        try
        {
            using var db = new ClinicDbContext();
            
            var query = db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .AsNoTracking();

            // 1. Role-Based Filtering
            if (_currentUser?.Role == "Doctor")
            {
                query = query.Where(a => a.DoctorId == _currentUser.Id);
            }
            else if (DoctorFilterComboBox?.SelectedItem is Doctor selectedDoctor && selectedDoctor.Id > 0)
            {
                query = query.Where(a => a.DoctorId == selectedDoctor.Id);
            }

            // 2. Date Filtering
            if (ScheduleDatePicker.SelectedDate.HasValue)
            {
                var date = ScheduleDatePicker.SelectedDate.Value.Date;
                query = query.Where(a => a.AppointmentDate >= date && a.AppointmentDate < date.AddDays(1));
            }

            // 3. Search Filtering (by Patient Name)
            string search = SearchTextBox.Text?.Trim() ?? "";
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(a => a.Patient.Name.ToLower().Contains(search.ToLower()));
            }

            _appointments = query.OrderBy(a => a.AppointmentDate).ToList();
            AppointmentsDataGrid.ItemsSource = null;
            AppointmentsDataGrid.ItemsSource = _appointments;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading schedule: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Filter_Changed(object sender, EventArgs e)
    {
        if (this.IsLoaded)
        {
            RefreshList();
            RefreshCalendar();
        }
    }

    private void MarkCompleted_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is Appointment app)
        {
            try
            {
                using var db = new ClinicDbContext();
                var dbApp = db.Appointments.Find(app.Id);
                if (dbApp != null)
                {
                    dbApp.Status = "Completed";
                    db.SaveChanges();
                    RefreshList();
                    
                    // Trigger analytics refresh in Dashboard if owner is Dashboard
                    (Window.GetWindow(this) as Dashboard)?.RefreshAnalytics();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating status: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void RescheduleAppointment_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is Appointment app)
        {
            try
            {
                using var db = new ClinicDbContext();
                var fullApp = db.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .AsNoTracking()
                    .FirstOrDefault(a => a.Id == app.Id);

                if (fullApp != null)
                {
                    var rescheduleWindow = new RescheduleWindow(fullApp);
                    rescheduleWindow.Owner = Window.GetWindow(this);
                    if (rescheduleWindow.ShowDialog() == true)
                    {
                        RefreshList();
                        (Window.GetWindow(this) as Dashboard)?.RefreshAnalytics();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening reschedule dialog: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void CancelAppointment_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is Appointment app)
        {
            var result = MessageBox.Show($"Are you sure you want to cancel the session for {app.Patient.Name} at {app.AppointmentDate:HH:mm}?", 
                "Confirm Cancellation", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using var db = new ClinicDbContext();
                    var dbApp = db.Appointments.Find(app.Id);
                    if (dbApp != null)
                    {
                        db.Appointments.Remove(dbApp);
                        db.SaveChanges();
                        RefreshList();
                        (Window.GetWindow(this) as Dashboard)?.RefreshAnalytics();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error canceling appointment: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}

// Converters for UI (Shared within view namespace)
public class BoolToOnlineBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isOnline)
        {
            return isOnline ? new SolidColorBrush(Color.FromRgb(37, 99, 235)) : new SolidColorBrush(Color.FromRgb(71, 85, 105));
        }
        return new SolidColorBrush(Color.FromRgb(71, 85, 105));
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class BoolToOnlineTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isOnline)
        {
            return isOnline ? "ONLINE" : "OFFLINE";
        }
        return "OFFLINE";
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class StatusToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value?.ToString() == "Scheduled" ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}
