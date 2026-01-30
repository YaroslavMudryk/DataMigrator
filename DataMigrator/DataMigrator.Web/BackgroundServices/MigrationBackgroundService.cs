using System.Diagnostics;
using System.Threading.Channels;
using DataMigrator.Web.Models;
using DataMigrator.Web.Services;

namespace DataMigrator.Web.BackgroundServices;

public class MigrationBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<MigrationBackgroundService> logger,
    Channel<MigrationJobModel> jobChannel) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Migration Background Service started");

        await foreach (var job in jobChannel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessMigrationJobAsync(job, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error processing migration job {job.Id}");
            }
        }
    }

    private async Task ProcessMigrationJobAsync(MigrationJobModel job, CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var jobService = scope.ServiceProvider.GetRequiredService<MigrationJobService>();
        var googleSheetsService = scope.ServiceProvider.GetRequiredService<GoogleSheetsService>();
        var hubService = scope.ServiceProvider.GetRequiredService<MigrationHubService>();
        
        IDatabaseService? dbService = job.DatabaseType switch
        {
            DatabaseType.PostgreSQL => scope.ServiceProvider.GetRequiredService<PostgresService>(),
            DatabaseType.SqlServer => scope.ServiceProvider.GetRequiredService<SqlServerService>(),
            _ => null
        };

        if (dbService == null)
        {
            logger.LogError($"Unsupported database type: {job.DatabaseType}");
            await jobService.UpdateJobStatusAsync(job.Id, MigrationStatus.Failed, "Unsupported database type");
            return;
        }

        try
        {
            logger.LogInformation($"Starting migration job {job.Id}");
            await jobService.UpdateJobStatusAsync(job.Id, MigrationStatus.InProgress);
            await hubService.SendStatusUpdate(job.Id, MigrationStatus.InProgress, "Migration started");

            // Step 1: Fetch all data from Google Sheets
            logger.LogInformation($"Fetching data from Google Sheets: {job.SpreadsheetId}/{job.SheetName}");
            await hubService.SendProgressUpdate(job.Id, new MigrationProgress
            {
                JobId = job.Id,
                Status = MigrationStatus.InProgress,
                CurrentOperation = "Fetching data from Google Sheets..."
            });

            var fetchStopwatch = Stopwatch.StartNew();
            var rows = await googleSheetsService.GetAllRowsAsync(job.SpreadsheetId, job.SheetName, 
                (fetchedCount) => 
                {
                    // Send progress update for fetched rows
                    _ = hubService.SendFetchedRowsUpdate(job.Id, fetchedCount);
                });
            fetchStopwatch.Stop();
            var fetchDurationMs = (int)fetchStopwatch.ElapsedMilliseconds;
            
            var totalRecords = rows.Count;
            
            logger.LogInformation($"Fetched {totalRecords} rows from Google Sheets in {fetchDurationMs}ms");
            await jobService.UpdateJobProgressAsync(job.Id, 0, totalRecords);

            // Step 2: Create table if needed
            if (job.CreateNewTable)
            {
                logger.LogInformation($"Creating new table: {job.TargetTable}");
                await hubService.SendProgressUpdate(job.Id, new MigrationProgress
                {
                    JobId = job.Id,
                    Status = MigrationStatus.InProgress,
                    TotalRecords = totalRecords,
                    CurrentOperation = "Creating database table..."
                });

                await dbService.CreateTableAsync(job.ConnectionString, job.TargetTable, job.ColumnMappings);
            }

            // Step 3: Insert data in batches
            logger.LogInformation($"Inserting data into {job.TargetTable}");
            const int batchSize = 5000;
            int processedRecords = 0;
            var insertStopwatch = Stopwatch.StartNew();

            for (int i = 0; i < rows.Count; i += batchSize)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    logger.LogWarning($"Migration job {job.Id} was cancelled");
                    await jobService.UpdateJobStatusAsync(job.Id, MigrationStatus.Failed, "Migration cancelled");
                    return;
                }

                var batch = rows.Skip(i).Take(batchSize).ToList();
                
                try
                {
                    var insertedCount = await dbService.BulkInsertAsync(
                        job.ConnectionString,
                        job.TargetTable,
                        job.ColumnMappings,
                        batch);

                    processedRecords += insertedCount;
                    await jobService.UpdateJobProgressAsync(job.Id, processedRecords, totalRecords);

                    await hubService.SendProgressUpdate(job.Id, new MigrationProgress
                    {
                        JobId = job.Id,
                        Status = MigrationStatus.InProgress,
                        RecordsMigrated = processedRecords,
                        TotalRecords = totalRecords,
                        CurrentOperation = $"Migrating records... ({processedRecords}/{totalRecords})"
                    });

                    logger.LogInformation($"Batch {i / batchSize + 1}: Inserted {insertedCount} records ({processedRecords}/{totalRecords})");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Error inserting batch starting at row {i}");
                    
                    // Attempt to rollback if table was created
                    if (job.CreateNewTable)
                    {
                        try
                        {
                            await dbService.DeleteAllRecordsAsync(job.ConnectionString, job.TargetTable);
                            logger.LogInformation($"Rolled back inserted records from table {job.TargetTable}");
                        }
                        catch (Exception rollbackEx)
                        {
                            logger.LogError(rollbackEx, "Failed to rollback inserted records");
                        }
                    }

                    await jobService.UpdateJobStatusAsync(job.Id, MigrationStatus.Failed, ex.Message);
                    await hubService.SendStatusUpdate(job.Id, MigrationStatus.Failed, $"Migration failed: {ex.Message}");
                    return;
                }
            }

            insertStopwatch.Stop();
            var insertDurationMs = (int)insertStopwatch.ElapsedMilliseconds;

            // Step 4: Mark as completed
            await jobService.UpdateJobStatusAsync(job.Id, MigrationStatus.Completed, null, fetchDurationMs, insertDurationMs);
            await hubService.SendTimingDetails(job.Id, fetchDurationMs, insertDurationMs);
            await hubService.SendStatusUpdate(job.Id, MigrationStatus.Completed, 
                $"Migration completed successfully. {processedRecords} records migrated.");

            logger.LogInformation($"Migration job {job.Id} completed successfully. Migrated {processedRecords} records. Fetch: {fetchDurationMs}ms, Insert: {insertDurationMs}ms");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"Fatal error in migration job {job.Id}");
            await jobService.UpdateJobStatusAsync(job.Id, MigrationStatus.Failed, ex.Message);
            await hubService.SendStatusUpdate(job.Id, MigrationStatus.Failed, $"Migration failed: {ex.Message}");
        }
    }
}
