using Npgsql;
using DataMigrator.Web.Models;
using System.Text;

namespace DataMigrator.Web.Services;

public class PostgresService : IDatabaseService
{
    private readonly ILogger<PostgresService> _logger;

    public PostgresService(ILogger<PostgresService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> TestConnectionAsync(string connectionString)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await connection.CloseAsync();
            _logger.LogInformation("PostgreSQL connection test successful");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PostgreSQL connection test failed");
            return false;
        }
    }

    public async Task<List<string>> GetTableNamesAsync(string connectionString)
    {
        var tables = new List<string>();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            var query = @"
                SELECT table_name 
                FROM information_schema.tables 
                WHERE table_schema = 'public' 
                AND table_type = 'BASE TABLE'
                ORDER BY table_name";

            await using var command = new NpgsqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                tables.Add(reader.GetString(0));
            }

            _logger.LogInformation($"Retrieved {tables.Count} tables from PostgreSQL");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving table names from PostgreSQL");
            throw;
        }

        return tables;
    }

    public async Task<TableSchema> GetTableSchemaAsync(string connectionString, string tableName)
    {
        var schema = new TableSchema { TableName = tableName };
        
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            var query = @"
                SELECT 
                    column_name, 
                    data_type, 
                    is_nullable,
                    CASE WHEN EXISTS (
                        SELECT 1 
                        FROM information_schema.table_constraints tc
                        JOIN information_schema.key_column_usage kcu 
                            ON tc.constraint_name = kcu.constraint_name
                        WHERE tc.table_name = @tableName 
                        AND tc.constraint_type = 'PRIMARY KEY'
                        AND kcu.column_name = c.column_name
                    ) THEN true ELSE false END as is_primary_key
                FROM information_schema.columns c
                WHERE table_name = @tableName
                ORDER BY ordinal_position";

            await using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@tableName", tableName);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                schema.Columns.Add(new ColumnSchema
                {
                    ColumnName = reader.GetString(0),
                    DataType = reader.GetString(1),
                    IsNullable = reader.GetString(2) == "YES",
                    IsPrimaryKey = reader.GetBoolean(3)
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
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            var sb = new StringBuilder();
            sb.AppendLine($"CREATE TABLE IF NOT EXISTS \"{tableName}\" (");
            sb.AppendLine("    id SERIAL PRIMARY KEY,");

            for (int i = 0; i < columns.Count; i++)
            {
                var col = columns[i];
                var dataType = GetDataTypeMapping(col.DataType);
                sb.Append($"    \"{col.TargetColumn}\" {dataType}");
                if (i < columns.Count - 1)
                    sb.AppendLine(",");
            }

            sb.AppendLine();
            sb.AppendLine(");");

            var createTableSql = sb.ToString();
            await using var command = new NpgsqlCommand(createTableSql, connection);
            await command.ExecuteNonQueryAsync();

            _logger.LogInformation($"Created table '{tableName}' in PostgreSQL");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error creating table '{tableName}' in PostgreSQL");
            throw;
        }
    }

    public async Task<int> BulkInsertAsync(string connectionString, string tableName, List<ColumnMapping> columns, List<IList<object>> rows)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                var columnNames = string.Join(", ", columns.Select(c => $"\"{c.TargetColumn}\""));
                var paramPlaceholders = string.Join(", ", columns.Select((_, i) => $"@p{i}"));
                var insertSql = $"INSERT INTO \"{tableName}\" ({columnNames}) VALUES ({paramPlaceholders})";

                int insertedCount = 0;

                foreach (var row in rows)
                {
                    await using var command = new NpgsqlCommand(insertSql, connection, transaction);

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
                _logger.LogInformation($"Inserted {insertedCount} rows into PostgreSQL table '{tableName}'");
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
            _logger.LogError(ex, $"Error bulk inserting into PostgreSQL table '{tableName}'");
            throw;
        }
    }

    public async Task DeleteAllRecordsAsync(string connectionString, string tableName)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            var deleteSql = $"DELETE FROM \"{tableName}\"";
            await using var command = new NpgsqlCommand(deleteSql, connection);
            var rowsDeleted = await command.ExecuteNonQueryAsync();

            _logger.LogInformation($"Deleted {rowsDeleted} rows from PostgreSQL table '{tableName}'");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting records from PostgreSQL table '{tableName}'");
            throw;
        }
    }

    public string GetDataTypeMapping(ColumnDataType dataType)
    {
        return dataType switch
        {
            ColumnDataType.Text => "TEXT",
            ColumnDataType.Integer => "INTEGER",
            ColumnDataType.BigInteger => "BIGINT",
            ColumnDataType.Decimal => "NUMERIC(18, 2)",
            ColumnDataType.Boolean => "BOOLEAN",
            ColumnDataType.DateTime => "TIMESTAMP",
            ColumnDataType.Date => "DATE",
            ColumnDataType.Time => "TIME",
            ColumnDataType.Json => "JSONB",
            _ => "TEXT"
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
                ColumnDataType.Boolean => bool.Parse(stringValue),
                ColumnDataType.DateTime => DateTime.Parse(stringValue),
                ColumnDataType.Date => DateOnly.Parse(stringValue),
                ColumnDataType.Time => TimeOnly.Parse(stringValue),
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
