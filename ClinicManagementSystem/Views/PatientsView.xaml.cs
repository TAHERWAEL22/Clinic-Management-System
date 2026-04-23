using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Views;

/// <summary>
/// Provides a searchable list of patients with role-based filtering and navigation to patient details.
/// </summary>
public partial class PatientsView : UserControl
{
    private List<Patient> _patients = new();
    private Doctor? _currentUser;

    public PatientsView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Initializes the view with user context and loads initial patient data.
    /// </summary>
    public void Initialize(Doctor user)
    {
        _currentUser = user;
        LoadDoctorsFilter();
        ReloadPatients();
    }

    private void LoadDoctorsFilter()
    {
        try
        {
            using var db = new ClinicDbContext();
            var doctors = db.Doctors.AsNoTracking().Where(d => d.Role == "Doctor").OrderBy(d => d.Name).ToList();
            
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
            MessageBox.Show($"Error loading filters: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Reloads the patient list from the database, applying role-based security 
    /// and administrative filters.
    /// </summary>
    public void ReloadPatients()
    {
        try
        {
            using var db = new ClinicDbContext();
            
            IQueryable<Patient> patientsQuery = db.Patients
                .Include(p => p.AssignedDoctors)
                .AsNoTracking();

            if (_currentUser?.Role == "Doctor")
            {
                patientsQuery = patientsQuery.Where(p => p.AssignedDoctors.Any(d => d.Id == _currentUser.Id));
            }
            else if (DoctorFilterComboBox?.SelectedItem is Doctor selectedDoctor && selectedDoctor.Id > 0)
            {
                patientsQuery = patientsQuery.Where(p => p.AssignedDoctors.Any(d => d.Id == selectedDoctor.Id));
            }

            _patients = patientsQuery.OrderBy(p => p.Name).ToList();

            var view = CollectionViewSource.GetDefaultView(_patients);
            view.Filter = FilterPatientBySearch;
            PatientsDataGrid.ItemsSource = view;
            view.Refresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading patients: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void RefreshList() => ReloadPatients();

    private bool FilterPatientBySearch(object obj)
    {
        if (obj is not Patient p) return false;

        var query = SearchTextBox.Text.Trim();
        if (string.IsNullOrEmpty(query)) return true;

        return p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
               || p.Phone.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (PatientsDataGrid.ItemsSource is ICollectionView view) view.Refresh();
    }

    private void DoctorFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (this.IsLoaded && _currentUser != null) ReloadPatients();
    }

    private void AddNewPatient_Click(object sender, RoutedEventArgs e)
    {
        var addWindow = new AddPatientWindow();
        addWindow.Owner = Window.GetWindow(this);
        if (addWindow.ShowDialog() == true) ReloadPatients();
    }

    private void PatientsDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (PatientsDataGrid.SelectedItem is Patient selectedPatient)
        {
            var dashboard = Window.GetWindow(this) as Dashboard;
            dashboard?.ShowPatientDetails(selectedPatient);
        }
    }
}
