using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using System.Collections.Generic;

namespace ClinicManagementSystem;

public partial class AddPatientWindow : Window
{
    // Helper class for UI doctor selection with financial inputs
    public class DoctorSelectionItem : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _isSelected;
        public bool IsSelected 
        { 
            get => _isSelected; 
            set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); } 
        }
        public Doctor Doctor { get; set; } = null!;
        public decimal AmountPaid { get; set; }
        public int SessionsPurchased { get; set; }
        public List<DayOption> DayOptions { get; set; } = new()
        {
            new DayOption { DayName = "Sat" },
            new DayOption { DayName = "Sun" },
            new DayOption { DayName = "Mon" },
            new DayOption { DayName = "Tue" },
            new DayOption { DayName = "Wed" },
            new DayOption { DayName = "Thu" },
            new DayOption { DayName = "Fri" }
        };

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    public class DayOption
    {
        public string DayName { get; set; } = string.Empty;
        public bool IsChecked { get; set; }
    }

    private List<DoctorSelectionItem> _doctorItems = new();

    public AddPatientWindow()
    {
        InitializeComponent();
        LoadDoctors();
        // Default DOB to a reasonable date
        DobInput.SelectedDate = DateTime.Now.AddYears(-30);
    }

    private void LoadDoctors()
    {
        try
        {
            using var db = new ClinicDbContext();
            var doctors = db.Doctors.Where(d => d.Role == "Doctor").OrderBy(d => d.Name).ToList();
            _doctorItems = doctors.Select(d => new DoctorSelectionItem { Doctor = d }).ToList();
            DoctorsDataGrid.ItemsSource = _doctorItems;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading medical staff: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void HeaderBorder_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string name = NameInput.Text.Trim();
        string phone = PhoneInput.Text.Trim();
        string gender = (GenderInput.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Female";
        DateTime? dob = DobInput.SelectedDate;
        var selectedItems = _doctorItems.Where(i => i.IsSelected).ToList();

        // Validations
        if (string.IsNullOrEmpty(name)) { MessageBox.Show("Patient name is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (string.IsNullOrEmpty(phone)) { MessageBox.Show("Phone number is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (!dob.HasValue) { MessageBox.Show("Date of birth is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (!selectedItems.Any()) { MessageBox.Show("Please assign at least one doctor and specify financial terms.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

        try
        {
            using var db = new ClinicDbContext();
            
            var newPatient = new Patient
            {
                Name = name,
                Phone = phone,
                Gender = gender,
                DateOfBirth = dob.Value,
                CreatedAt = DateTime.Now
            };

            db.Patients.Add(newPatient);
            db.SaveChanges(); // Save to get PatientId

            var now = DateTime.Now;

            // Add assignments with financial details
            foreach (var item in selectedItems)
            {
                var assignment = new PatientDoctor
                {
                    PatientId = newPatient.Id,
                    DoctorId = item.Doctor.Id,
                    AmountPaid = item.AmountPaid,
                    SessionsPurchased = item.SessionsPurchased,
                    PreferredDays = string.Join(", ", item.DayOptions.Where(d => d.IsChecked).Select(d => d.DayName))
                };
                db.PatientDoctors.Add(assignment);

                // Update Doctor's MonthlyEarning archive for the current month
                var archive = db.MonthlyEarnings
                    .FirstOrDefault(e => e.DoctorId == item.Doctor.Id && e.Month == now.Month && e.Year == now.Year);

                if (archive != null)
                {
                    // Since the dashboard calculates revenue as (CurrentTotal - StartOfMonthTotal),
                    // adding to current payments automatically reflects in the dashboard.
                    // However, we must ensure an archive entry exists for the START of the month.
                }
                else
                {
                    // If no archive exists for this month yet, create one with the current total BEFORE this new payment
                    // SQLite decimal sum fix: use AsEnumerable() for client-side aggregation
                    decimal currentTotalRevenue = db.PatientDoctors
                        .Where(pd => pd.DoctorId == item.Doctor.Id)
                        .AsEnumerable()
                        .Sum(pd => (decimal?)pd.AmountPaid) ?? 0m;

                    db.MonthlyEarnings.Add(new MonthlyEarning
                    {
                        DoctorId = item.Doctor.Id,
                        Month = now.Month,
                        Year = now.Year,
                        TotalAmount = currentTotalRevenue,
                        ArchivedAt = now
                    });
                }
            }
            
            db.SaveChanges();

            DialogResult = true;
            this.Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Critical error saving patient: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        this.Close();
    }
}
