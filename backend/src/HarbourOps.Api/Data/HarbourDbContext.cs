using HarbourOps.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace HarbourOps.Api.Data;

public class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options)
{
    public DbSet<Vessel> Vessels => Set<Vessel>();
    public DbSet<MaintenanceTask> MaintenanceTasks => Set<MaintenanceTask>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Vessel>(e =>
        {
            e.Property(v => v.Name).HasMaxLength(120).IsRequired();
            e.Property(v => v.ImoNumber).HasMaxLength(7).IsRequired();
            e.HasIndex(v => v.ImoNumber).IsUnique();
            e.Property(v => v.HomePort).HasMaxLength(120);
            e.Property(v => v.Type).HasConversion<string>().HasMaxLength(30);
        });

        b.Entity<MaintenanceTask>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(200).IsRequired();
            e.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.CompletedBy).HasMaxLength(120);
            e.Ignore(t => t.IsCompleted);
            e.HasIndex(t => new { t.VesselId, t.DueDate });
            e.HasOne(t => t.Vessel).WithMany(v => v.Tasks).HasForeignKey(t => t.VesselId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
