using Microsoft.Data.SqlClient;
using DataMigrator.Web.Models;
using System.Text;

namespace DataMigrator.Web.Services;

public class SqlServerService : IDatabaseService
{
    private readonly ILogger<SqlServerService> _logger;

    public SqlServerService(ILogger<SqlServerService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> TestConnectionAsync(string connectionString)
    {
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            await connection.CloseAsync();
            _logger.LogInformation("SQL Server connection test successful");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SQL Server connection test failed");
            return false;
        }
    }

    public async Task<List<string>> GetTableNamesAsync(string connectionString)
    {
        var tables = new List<string>();
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var query = @"
                SELECT TABLE_NAME 
                FROM INFORMATION_SCHEMA.TABLES 
                WHERE TABLE_TYPE = 'BASE TABLE'
                ORDER BY TABLE_NAME";

            await using var command = new SqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                tables.Add(reader.GetString(0));
            }

            _logger.LogInformation($"Retrieved {tables.Count} tables from SQL Server");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving table names from SQL Server");
            throw;
        }

        return tables;
    }

    public async Task<TableSchema> GetTableSchemaAsync(string connectionString, string tableName)
    {
        var schema = new TableSchema { TableName = tableName };
        
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var query = @"
                SELECT 
                    c.COLUMN_NAME, 
                    c.DATA_TYPE, 
                    c.IS_NULLABLE,
                    CASE WHEN pk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END as IS_PRIMARY_KEY
                FROM INFORMATION_SCHEMA.COLUMNS c
                LEFT JOIN (
                    SELECT ku.TABLE_NAME, ku.COLUMN_NAME
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                    JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku
                        ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                    WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                ) pk ON c.TABLE_NAME = pk.TABLE_NAME AND c.COLUMN_NAME = pk.COLUMN_NAME
                WHERE c.TABLE_NAME = @tableName
                ORDER BY c.ORDINAL_POSITION";

            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@tableName", tableName);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                schema.Columns.Add(new ColumnSchema
                {
                    ColumnName = reader.GetString(0),
                    DataType = reader.GetString(1),
                    IsNullable = reader.GetString(2) == "YES",
                    IsPrimaryKey = reader.GetInt32(3) == 1
                });
            }

            _logger.LogInformation($"Retrieved schema for table '{tableName}' with {schema.Columns.Count} columns");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error retrieving schema for table '{tableName}'");
            throw;
        }

        return schema;
    }

    public async Task CreateTableAsync(string connectionString, string tableName, List<ColumnMapping> columns)
    {
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var sb = new StringBuilder();
            sb.AppendLine($"IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[{tableName}]') AND type in (N'U'))");
            sb.AppendLine("BEGIN");
            sb.AppendLine($"    CREATE TABLE [dbo].[{tableName}] (");
            sb.AppendLine("        [Id] INT IDENTITY(1,1) PRIMARY KEY,");

            for (int i = 0; i < columns.Count; i++)
            {
                var col = columns[i];
                var dataType = GetDataTypeMapping(col.DataType);
                sb.Append($"        [{col.TargetColumn}] {dataType}");
                if (i < columns.Count - 1)
                    sb.AppendLine(",");
            }

            sb.AppendLine();
            sb.AppendLine("    );");
            sb.AppendLine("END");

            var createTableSql = sb.ToString();
            await using var command = new SqlCommand(createTableSql, connection);
            await command.ExecuteNonQueryAsync();

            _logger.LogInformation($"Created table '{tableName}' in SQL Server");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error creating table '{tableName}' in SQL Server");
            throw;
        }
    }

    public async Task<int> BulkInsertAsync(string connectionString, string tableName, List<ColumnMapping> columns, List<IList<object>> rows)
    {
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                var columnNames = string.Join(", ", columns.Select(c => $"[{c.TargetColumn}]"));
                var paramPlaceholders = string.Join(", ", columns.Select((_, i) => $"@p{i}"));
                var insertSql = $"INSERT INTO [dbo].[{tableName}] ({columnNames}) VALUES ({paramPlaceholders})";

                int insertedCount = 0;

                foreach (var row in rows)
                {
                    await using var command = new SqlCommand(insertSql, connection, transaction);

                    for (int i = 0; i < columns.Count; i++)
                    {
                        var mapping = columns[i];
                        var value = mapping.SourceIndex < row.Count ? row[mapping.SourceIndex] : null;
                        command.Parameters.AddWithValue($"@p{i}", ConvertValue(value, mapping.DataType) ?? DBNull.Value);
                    }

                    await command.ExecuteNonQueryAsync();
                    insertedCount++;
                }

                await transaction.CommitAsync();
                _logger.LogInformation($"Inserted {insertedCount} rows into SQL Server table '{tableName}'");
                return insertedCount;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error bulk inserting into SQL Server table '{tableName}'");
            throw;
        }
    }

    public async Task DeleteAllRecordsAsync(string connectionString, string tableName)
    {
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var deleteSql = $"DELETE FROM [dbo].[{tableName}]";
            await using var command = new SqlCommand(deleteSql, connection);
            var rowsDeleted = await command.ExecuteNonQueryAsync();

            _logger.LogInformation($"Deleted {rowsDeleted} rows from SQL Server table '{tableName}'");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting records from SQL Server table '{tableName}'");
            throw;
        }
    }

    public string GetDataTypeMapping(ColumnDataType dataType)
    {
        return dataType switch
        {
            ColumnDataType.Text => "NVARCHAR(MAX)",
            ColumnDataType.Integer => "INT",
            ColumnDataType.BigInteger => "BIGINT",
            ColumnDataType.Decimal => "DECIMAL(18, 2)",
            ColumnDataType.Boolean => "BIT",
            ColumnDataType.DateTime => "DATETIME2",
            ColumnDataType.Date => "DATE",
            ColumnDataType.Time => "TIME",
            ColumnDataType.Json => "NVARCHAR(MAX)",
            _ => "NVARCHAR(MAX)"
        };
    }

    private object? ConvertValue(object? value, ColumnDataType dataType)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            return null;

        var stringValue = value.ToString()!;

        try
        {
            return dataType switch
            {
                ColumnDataType.Integer => int.Parse(stringValue),
                ColumnDataType.BigInteger => long.Parse(stringValue),
                ColumnDataType.Decimal => decimal.Parse(stringValue),
                ColumnDataType.Boolean => stringValue.ToLower() switch
                {
                    "true" or "1" or "yes" => true,
                    "false" or "0" or "no" => false,
                    _ => bool.Parse(stringValue)
                },
                ColumnDataType.DateTime => DateTime.Parse(stringValue),
                ColumnDataType.Date => DateOnly.Parse(stringValue).ToString("yyyy-MM-dd"),
                ColumnDataType.Time => TimeOnly.Parse(stringValue).ToString("HH:mm:ss"),
                _ => stringValue
            };
        }
        catch
        {
            _logger.LogWarning($"Failed to convert value '{stringValue}' to {dataType}, using null");
            return null;
        }
    }
}
