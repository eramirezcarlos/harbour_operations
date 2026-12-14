using HarbourOps.Api.Domain;

namespace HarbourOps.Api.Data;

public static class SeedData
{
    public static void Ensure(HarbourDbContext db)
    {
        if (db.Vessels.Any()) return;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var tug = new Vessel { Name = "Salish Spirit", ImoNumber = "9074729", Type = VesselType.Tug, HomePort = "Vancouver" };
        var osv = new Vessel { Name = "North Sea Venture", ImoNumber = "9176187", Type = VesselType.OffshoreSupply, HomePort = "Aberdeen" };
        var ferry = new Vessel { Name = "Island Link", ImoNumber = "9224439", Type = VesselType.Ferry, HomePort = "Victoria" };

        tug.Tasks.AddRange(new[]
        {
            new MaintenanceTask { Title = "Main engine oil change", Priority = TaskPriority.High, DueDate = today.AddDays(-3), RecurrenceDays = 90 },
            new MaintenanceTask { Title = "Inspect towing winch brake", Priority = TaskPriority.Critical, DueDate = today.AddDays(2), RecurrenceDays = 30 },
            new MaintenanceTask { Title = "Lifejacket inventory check", DueDate = today.AddDays(20), RecurrenceDays = 180 }
        });
        osv.Tasks.AddRange(new[]
        {
            new MaintenanceTask { Title = "Dynamic positioning system test", Priority = TaskPriority.Critical, DueDate = today.AddDays(5), RecurrenceDays = 30 },
            new MaintenanceTask { Title = "Crane load test certification", Priority = TaskPriority.High, DueDate = today.AddDays(45), RecurrenceDays = 365 }
        });
        ferry.Tasks.Add(new MaintenanceTask { Title = "Fire suppression system service", Priority = TaskPriority.High, DueDate = today.AddDays(-10), RecurrenceDays = 365 });

        db.Vessels.AddRange(tug, osv, ferry);
        db.SaveChanges();
    }
}
