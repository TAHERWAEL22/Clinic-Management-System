using System;
using System.Linq;
using System.Windows;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;

namespace ClinicManagementSystem;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string email = EmailTextBox.Text.Trim();
            string password = LoginPasswordBox.Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both email and password.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new ClinicDbContext();
            // Ensure DB is seeded and schema is correct
            DbInitializer.SeedIfEmpty(db);

            // Find user in Doctors table (acts as the User table for this system)
            var user = db.Doctors.FirstOrDefault(d => d.Email == email && d.PasswordHash == password);

            if (user != null)
            {
                var dashboard = new Dashboard(user);
                dashboard.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Invalid email or password.", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Critical error during login: {ex.Message}", "System Crash Guard", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
