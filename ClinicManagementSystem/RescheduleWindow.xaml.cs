using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace ClinicManagementSystem;

public partial class RescheduleWindow : Window
{
    private readonly Appointment _originalAppointment;
    private DateTime? _selectedTime;

    public RescheduleWindow(Appointment appointment)
    {
        InitializeComponent();
        _originalAppointment = appointment;
        
        NewDatePicker.SelectedDate = appointment.AppointmentDate.Date;
        AppointmentSummaryText.Text = $"Rescheduling {appointment.Patient.Name} with {appointment.Doctor.Name}";
        
        GenerateTimeSlots(appointment.AppointmentDate.Date);
    }

    private void GenerateTimeSlots(DateTime date)
    {
        TimeSlotsPanel.Children.Clear();
        
        try
        {
            using var db = new ClinicDbContext();
            // Fetch all doctor appointments for that day EXCEPT the one being rescheduled
            var appointments = db.Appointments
                .Where(a => a.DoctorId == _originalAppointment.DoctorId && 
                           a.AppointmentDate.Date == date.Date && 
                           a.Id != _originalAppointment.Id)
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
                        Width = 80, Height = 40, Margin = new Thickness(6),
                        IsEnabled = !isTaken,
                        Tag = slot,
                        Style = (Style)FindResource(isTaken ? "SecondaryButtonStyle" : "PrimaryButtonStyle")
                    };

                    if (!isTaken)
                    {
                        btn.Click += (s, e) => {
                            _selectedTime = (DateTime)((Button)s).Tag;
                            SelectedTimeText.Text = _selectedTime.Value.ToString("dd/MM/yyyy HH:mm");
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
        catch (Exception ex)
        {
            MessageBox.Show($"Error generating slots: {ex.Message}", "System Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void NewDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NewDatePicker.SelectedDate.HasValue)
        {
            GenerateTimeSlots(NewDatePicker.SelectedDate.Value);
            _selectedTime = null;
            SelectedTimeText.Text = "None Selected";
        }
    }

    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedTime.HasValue)
        {
            MessageBox.Show("Please select an available time slot.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new ClinicDbContext();
            
            // Hard-Lock Conflict Validation (Double check Rule A and B)
            // Rule A: Doctor conflict (excluding self)
            bool doctorBusy = db.Appointments.Any(a => 
                a.Id != _originalAppointment.Id &&
                a.DoctorId == _originalAppointment.DoctorId && 
                _selectedTime.Value < a.AppointmentDate.AddMinutes(a.DurationMinutes) && 
                _selectedTime.Value.AddMinutes(30) > a.AppointmentDate);

            if (doctorBusy)
            {
                MessageBox.Show("The doctor is busy at this new time. Please choose another slot.", "Rule A: Doctor Conflict", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Rule B: Patient conflict (excluding self)
            bool patientBusy = db.Appointments.Any(a => 
                a.Id != _originalAppointment.Id &&
                a.PatientId == _originalAppointment.PatientId && 
                _selectedTime.Value < a.AppointmentDate.AddMinutes(a.DurationMinutes) && 
                _selectedTime.Value.AddMinutes(30) > a.AppointmentDate);

            if (patientBusy)
            {
                MessageBox.Show("This patient already has another session scheduled with a different doctor at this time.", "Rule B: Patient Conflict", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var app = db.Appointments.Find(_originalAppointment.Id);
            if (app != null)
            {
                app.AppointmentDate = _selectedTime.Value;
                db.SaveChanges();
                
                MessageBox.Show("Appointment successfully rescheduled.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                this.Close();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Rescheduling failed: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        this.Close();
    }
}
