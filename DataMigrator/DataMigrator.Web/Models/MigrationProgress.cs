namespace DataMigrator.Web.Models;

public class MigrationProgress
{
    public Guid JobId { get; set; }
    public MigrationStatus Status { get; set; }
    public int RecordsMigrated { get; set; }
    public int TotalRecords { get; set; }
    public string? CurrentOperation { get; set; }
    public string? ErrorMessage { get; set; }
}
