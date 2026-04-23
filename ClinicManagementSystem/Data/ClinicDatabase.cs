using System.IO;
using System;
using Microsoft.Extensions.Configuration;

namespace ClinicManagementSystem.Data;

public static class ClinicDatabase
{
    private static IConfiguration? _configuration;

    public static string GetConnectionString()
    {
        if (_configuration == null)
        {
            try
            {
                var builder = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                _configuration = builder.Build();
            }
            catch
            {
                // Fallback if config loading fails
                return GetDefaultConnectionString();
            }
        }

        var connectionString = _configuration.GetConnectionString("ClinicDb");
        return string.IsNullOrEmpty(connectionString) ? GetDefaultConnectionString() : connectionString;
    }

    private static string GetDefaultConnectionString()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ClinicManagementSystem");
        Directory.CreateDirectory(folder);
        var dbPath = Path.Combine(folder, "clinic.db");
        return $"Data Source={dbPath}";
    }
}
