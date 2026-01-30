using DataMigrator.Web.Models;

namespace DataMigrator.Web.Services;

public interface IDatabaseService
{
    Task<bool> TestConnectionAsync(string connectionString);
    Task<List<string>> GetTableNamesAsync(string connectionString);
    Task<TableSchema> GetTableSchemaAsync(string connectionString, string tableName);
    Task CreateTableAsync(string connectionString, string tableName, List<ColumnMapping> columns);
    Task<int> BulkInsertAsync(string connectionString, string tableName, List<ColumnMapping> columns, List<IList<object>> rows);
    Task DeleteAllRecordsAsync(string connectionString, string tableName);
    string GetDataTypeMapping(ColumnDataType dataType);
}
