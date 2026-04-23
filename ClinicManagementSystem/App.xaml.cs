using System.Windows;
using ClinicManagementSystem.Data;

namespace ClinicManagementSystem;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        using var db = new ClinicDbContext();
        db.Database.EnsureCreated();
        DbInitializer.SeedIfEmpty(db);
    }
}
