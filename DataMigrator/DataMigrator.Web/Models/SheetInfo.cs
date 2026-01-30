namespace DataMigrator.Web.Models;

public class SheetInfo
{
    public string SheetName { get; set; } = string.Empty;
    public List<ColumnInfo> Columns { get; set; } = new();
    public List<List<object>> SampleRows { get; set; } = new();
}

public class ColumnInfo
{
    public string Name { get; set; } = string.Empty;
    public int Index { get; set; }
    public bool IsSelected { get; set; }
    public ColumnDataType DataType { get; set; } = ColumnDataType.Text;
    public string TargetColumnName { get; set; } = string.Empty;
    public string? MapToExistingColumn { get; set; }
}
