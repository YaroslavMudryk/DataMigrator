using Microsoft.EntityFrameworkCore;
using DataMigrator.Web.Models;

namespace DataMigrator.Web.Data;

public class MigrationDbContext : DbContext
{
    public MigrationDbContext(DbContextOptions<MigrationDbContext> options) : base(options)
    {
    }

    public DbSet<MigrationJob> MigrationJobs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MigrationJob>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SpreadsheetId).IsRequired().HasMaxLength(500);
            entity.Property(e => e.SheetName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.TargetTable).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ConnectionString).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.ColumnMappingsJson).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.DatabaseType).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);
        });
    }
}

public class MigrationJob
{
    public Guid Id { get; set; }
    public string SpreadsheetId { get; set; } = string.Empty;
    public string SheetName { get; set; } = string.Empty;
    public string ColumnMappingsJson { get; set; } = string.Empty;
    public DatabaseType DatabaseType { get; set; }
    public string ConnectionString { get; set; } = string.Empty;
    public string TargetTable { get; set; } = string.Empty;
    public bool CreateNewTable { get; set; }
    public MigrationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int RecordsMigrated { get; set; }
    public int TotalRecords { get; set; }
    public string? ErrorMessage { get; set; }
    public int FetchDurationMs { get; set; }
    public int InsertDurationMs { get; set; }
}
