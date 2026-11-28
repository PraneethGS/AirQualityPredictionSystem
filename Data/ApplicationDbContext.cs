using AirQualityPredictionSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<AQIStation> AQIStations => Set<AQIStation>();
    public DbSet<AQIRecord> AQIRecords => Set<AQIRecord>();
    public DbSet<AQIPrediction> AQIPredictions => Set<AQIPrediction>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<RouteHistory> RouteHistories => Set<RouteHistory>();
    public DbSet<SavedRoute> SavedRoutes => Set<SavedRoute>();
    public DbSet<UserActivityLog> UserActivityLogs => Set<UserActivityLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName).HasMaxLength(200);
            entity.Property(user => user.City).HasMaxLength(100);
            entity.Property(user => user.State).HasMaxLength(100);
            entity.Property(user => user.Country).HasMaxLength(100);
        });

        builder.Entity<UserPreference>(entity =>
        {
            entity.HasIndex(preference => preference.UserId).IsUnique();
            entity.Property(preference => preference.PM25AlertThreshold).HasPrecision(18, 4);
            entity.Property(preference => preference.PM10AlertThreshold).HasPrecision(18, 4);
            entity.Property(preference => preference.EnableNotifications).HasDefaultValue(true);
            entity.Property(preference => preference.AlertFrequency).HasDefaultValue("Immediate");
            entity.HasOne(preference => preference.User)
                .WithOne(user => user.UserPreference)
                .HasForeignKey<UserPreference>(preference => preference.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AQIStation>(entity =>
        {
            entity.HasIndex(station => new { station.City, station.StationName }).IsUnique();
            entity.HasIndex(station => station.StationCode)
                .IsUnique()
                .HasFilter("[StationCode] IS NOT NULL");
            entity.Property(station => station.Latitude).HasPrecision(9, 6);
            entity.Property(station => station.Longitude).HasPrecision(9, 6);
            entity.Property(station => station.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        builder.Entity<AQIRecord>(entity =>
        {
            entity.HasIndex(record => new { record.StationId, record.RecordedAt, record.DataSource }).IsUnique();
            entity.HasIndex(record => new { record.StationId, record.RecordedAt });
            entity.Property(record => record.PM25).HasPrecision(18, 4);
            entity.Property(record => record.PM10).HasPrecision(18, 4);
            entity.Property(record => record.NO2).HasPrecision(18, 4);
            entity.Property(record => record.SO2).HasPrecision(18, 4);
            entity.Property(record => record.CO).HasPrecision(18, 4);
            entity.Property(record => record.O3).HasPrecision(18, 4);
            entity.Property(record => record.NH3).HasPrecision(18, 4);

            entity.HasOne(record => record.Station)
                .WithMany(station => station.Records)
                .HasForeignKey(record => record.StationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AQIPrediction>(entity =>
        {
            entity.HasIndex(prediction => new
            {
                prediction.StationId,
                prediction.PredictionTime,
                prediction.ForecastHorizon,
                prediction.ModelName
            }).IsUnique();
            entity.HasIndex(prediction => new { prediction.StationId, prediction.PredictionTime });

            entity.HasOne(prediction => prediction.Station)
                .WithMany(station => station.Predictions)
                .HasForeignKey(prediction => prediction.StationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Alert>(entity =>
        {
            entity.HasIndex(alert => new { alert.UserId, alert.CreatedAt });
            entity.Property(alert => alert.Severity).HasDefaultValue("Warning");
            entity.HasOne(alert => alert.User)
                .WithMany(user => user.Alerts)
                .HasForeignKey(alert => alert.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(alert => alert.Station)
                .WithMany()
                .HasForeignKey(alert => alert.StationId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<RouteHistory>(entity =>
        {
            entity.HasIndex(route => new { route.UserId, route.CreatedAt });
            entity.Property(route => route.Distance).HasPrecision(18, 3);
            entity.Property(route => route.PollutionScore).HasPrecision(5, 2);
            entity.HasOne(route => route.User)
                .WithMany(user => user.RouteHistories)
                .HasForeignKey(route => route.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SavedRoute>(entity =>
        {
            entity.HasIndex(route => new { route.UserId, route.CreatedAt });
            entity.Property(route => route.DistanceKilometers).HasPrecision(18, 3);
            entity.Property(route => route.PollutionExposure).HasPrecision(18, 4);
            entity.Property(route => route.RouteScore).HasPrecision(18, 4);
            entity.HasOne(route => route.User)
                .WithMany(user => user.SavedRoutes)
                .HasForeignKey(route => route.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UserActivityLog>(entity =>
        {
            entity.HasIndex(log => new { log.UserId, log.CreatedAt });
            entity.HasOne(log => log.User)
                .WithMany(user => user.ActivityLogs)
                .HasForeignKey(log => log.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}