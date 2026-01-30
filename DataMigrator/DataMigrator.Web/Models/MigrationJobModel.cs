namespace DataMigrator.Web.Models;

public class MigrationJobModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SpreadsheetId { get; set; } = string.Empty;
    public string SheetName { get; set; } = string.Empty;
    public List<ColumnMapping> ColumnMappings { get; set; } = new();
    public DatabaseType DatabaseType { get; set; }
    public string ConnectionString { get; set; } = string.Empty;
    public string TargetTable { get; set; } = string.Empty;
    public bool CreateNewTable { get; set; }
    public MigrationStatus Status { get; set; } = MigrationStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int RecordsMigrated { get; set; }
    public int TotalRecords { get; set; }
    public string? ErrorMessage { get; set; }
    public int FetchDurationMs { get; set; }
    public int InsertDurationMs { get; set; }
}

public class ColumnMapping
{
    public string SourceColumn { get; set; } = string.Empty;
    public int SourceIndex { get; set; }
    public string TargetColumn { get; set; } = string.Empty;
    public ColumnDataType DataType { get; set; }
}
