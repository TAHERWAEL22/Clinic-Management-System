using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace ClinicManagementSystem;

/// <summary>
/// Window for viewing historical monthly earnings and performance snapshots for a specific doctor.
/// </summary>
public partial class EarningsHistoryWindow : Window
{
    private readonly Doctor _doctor;
    
    /// <summary>
    /// Item representation for historical monthly revenue display.
    /// </summary>
    public class EarningHistoryItem
    {
        public string PeriodDisplay { get; set; } = string.Empty;
        public string AmountDisplay { get; set; } = string.Empty;
        public DateTime ArchivedAt { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
    }

    public EarningsHistoryWindow(Doctor doctor)
    {
        InitializeComponent();
        _doctor = doctor;
        LoadYears();
        RefreshHistory();

        this.Title = $"Earnings History - {doctor.Name}";
    }

    private void LoadYears()
    {
        try
        {
            using var db = new ClinicDbContext();
            var years = db.MonthlyEarnings
                .AsNoTracking()
                .Where(e => e.DoctorId == _doctor.Id)
                .Select(e => e.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();

            if (!years.Contains(DateTime.Now.Year)) years.Insert(0, DateTime.Now.Year);
            
            YearFilterComboBox.ItemsSource = years;
            YearFilterComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading years: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Calculates and displays monthly earnings by comparing consecutive cumulative snapshots.
    /// </summary>
    private void RefreshHistory()
    {
        try
        {
            using var db = new ClinicDbContext();
            int selectedYear = (int?)YearFilterComboBox.SelectedItem ?? DateTime.Now.Year;
            
            var earnings = db.MonthlyEarnings
                .AsNoTracking()
                .Where(e => e.DoctorId == _doctor.Id && e.Year == selectedYear)
                .OrderByDescending(e => e.Month)
                .ToList();

            var historyItems = new List<EarningHistoryItem>();
            
            for (int i = 0; i < earnings.Count - 1; i++)
            {
                var current = earnings[i];
                var previous = earnings[i + 1];
                
                // Monthly earning = Current Cumulative Snapshot - Previous Cumulative Snapshot.
                decimal monthEarnings = Math.Max(0, current.TotalAmount - previous.TotalAmount);
                
                historyItems.Add(new EarningHistoryItem
                {
                    PeriodDisplay = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(current.Month)} {current.Year}",
                    AmountDisplay = monthEarnings.ToString("N2") + " ج.م",
                    ArchivedAt = current.ArchivedAt,
                    Year = current.Year,
                    Month = current.Month
                });
            }

            EarningsGrid.ItemsSource = historyItems;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading history: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void YearFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshHistory();
}
