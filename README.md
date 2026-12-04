# Clinic Management System

A Windows desktop (WPF, .NET 8) application for managing a small clinic:
patients, doctors, appointments and monthly earnings, stored in a local
SQLite database via Entity Framework Core.

## Features

- Patient records: add, edit and browse patients with full details.
- Doctor management with patient-doctor assignment.
- Appointment scheduling with a reschedule window.
- Dashboard home view and an earnings history report.
- Local-first storage: everything stays in a single `clinic.db` SQLite file.

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| UI | WPF (XAML), .NET 8 |
| Data | Entity Framework Core + SQLite |
| Config | `appsettings.json` connection string |

## Getting Started

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download) (Windows).
2. Restore and build:

   ```bash
   dotnet restore ClinicManagementSystem/ClinicManagementSystem.csproj
   dotnet build ClinicManagementSystem/ClinicManagementSystem.csproj
   ```

3. Run:

   ```bash
   dotnet run --project ClinicManagementSystem/ClinicManagementSystem.csproj
   ```

The database is created automatically on first run. By default it lives in
the app's working directory (`clinic.db`); edit
`ClinicManagementSystem/appsettings.json` to point elsewhere.

## Project Structure

```
ClinicManagementSystem/
  Data/       EF Core context, connection helper, seeding
  Models/     Patient, Doctor, Appointment, MonthlyEarning, PatientDoctor
  Views/      Home, Patients, PatientDetails, Appointments (WPF user controls)
  *.xaml      Main window, dashboard and dialog windows
```
