using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data.Entities;
using OPlenty.Shared.Enums;

namespace OPlenty.Api.Data;

public class OPlentyDbContext(DbContextOptions<OPlentyDbContext> options) : DbContext(options)
{
    public DbSet<Farm> Farms => Set<Farm>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LandLot> LandLots => Set<LandLot>();
    public DbSet<Crop> Crops => Set<Crop>();
    public DbSet<IoTNode> IoTNodes => Set<IoTNode>();
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    public DbSet<CameraCapture> CameraCaptures => Set<CameraCapture>();
    public DbSet<PhytosanitaryDiagnostic> PhytosanitaryDiagnostics => Set<PhytosanitaryDiagnostic>();
    public DbSet<FieldAlert> FieldAlerts => Set<FieldAlert>();
    public DbSet<AlertSettings> AlertSettings => Set<AlertSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Enums como texto legible en BD (Optimo, Critica, EnRevision...).
        builder.Properties<LotHealthStatus>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<AlertSeverity>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<AlertStatus>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<NodeType>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<NodeStatus>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<UserRole>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<CaptureReviewStatus>().HaveConversion<string>().HaveMaxLength(20);

        builder.Properties<decimal>().HavePrecision(12, 2);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Farm>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Location).HasMaxLength(200).IsRequired();
        });

        b.Entity<User>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Email).HasMaxLength(160).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(256).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<LandLot>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.Location).HasMaxLength(200);
            e.HasOne(x => x.Farm).WithMany(f => f.LandLots).HasForeignKey(x => x.FarmId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Crop>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.Variety).HasMaxLength(80);
            e.Property(x => x.PhenologicalStage).HasMaxLength(80);
            e.Property(x => x.RecommendedAction).HasMaxLength(300);
            e.HasOne(x => x.LandLot).WithMany(l => l.Crops).HasForeignKey(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<IoTNode>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne(x => x.LandLot).WithMany(l => l.Nodes).HasForeignKey(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
        });

        // SQL Server no permite múltiples rutas de cascada: lote→lecturas (cascade) y nodo→lecturas (NoAction).
        b.Entity<SensorReading>(e =>
        {
            e.HasIndex(x => new { x.LandLotId, x.RecordedAt });
            e.Property(x => x.SoilMoisturePct).HasPrecision(5, 2);
            e.Property(x => x.TemperatureC).HasPrecision(5, 2);
            e.HasOne(x => x.LandLot).WithMany(l => l.Readings).HasForeignKey(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.IoTNode).WithMany(n => n.Readings).HasForeignKey(x => x.IoTNodeId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<CameraCapture>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            e.Property(x => x.AiSummaryTitle).HasMaxLength(150).IsRequired();
            e.Property(x => x.AiSummaryDetail).HasMaxLength(1000);
            e.HasOne(x => x.LandLot).WithMany().HasForeignKey(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.IoTNode).WithMany(n => n.Captures).HasForeignKey(x => x.IoTNodeId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<PhytosanitaryDiagnostic>(e =>
        {
            e.Property(x => x.CropName).HasMaxLength(80).IsRequired();
            e.Property(x => x.ImageUrl).HasMaxLength(500);
            e.Property(x => x.SymptomsText).HasMaxLength(1000);
            e.Property(x => x.DurationText).HasMaxLength(100);
            e.Property(x => x.AiResultTitle).HasMaxLength(150).IsRequired();
            e.Property(x => x.AiResultDetail).HasMaxLength(2000).IsRequired();
            e.Property(x => x.ModelUsed).HasMaxLength(80);
            e.Property(x => x.SoilMoistureSnapshot).HasPrecision(5, 2);
            e.Property(x => x.TemperatureSnapshot).HasPrecision(5, 2);
            e.Property(x => x.EstimatedTokenSavingsPct).HasPrecision(5, 2);
            e.HasOne(x => x.LandLot).WithMany().HasForeignKey(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FieldAlert>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.TechnicianNotes).HasMaxLength(1000);
            e.Property(x => x.SoilMoisturePct).HasPrecision(5, 2);
            e.Property(x => x.TemperatureC).HasPrecision(5, 2);
            e.HasIndex(x => new { x.LandLotId, x.Status });
            e.HasOne(x => x.LandLot).WithMany(l => l.Alerts).HasForeignKey(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<AlertSettings>(e =>
        {
            e.Property(x => x.RecipientEmail).HasMaxLength(160);
            e.Property(x => x.MoistureThresholdPct).HasPrecision(5, 2);
            e.HasIndex(x => x.LandLotId).IsUnique();
            e.HasOne(x => x.LandLot).WithOne(l => l.AlertSettings).HasForeignKey<AlertSettings>(x => x.LandLotId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LandLot>().Property(x => x.MoistureThresholdPct).HasPrecision(5, 2);
    }
}
