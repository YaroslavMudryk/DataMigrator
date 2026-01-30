using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Threading.Channels;
using DataMigrator.Web.Data;
using DataMigrator.Web.Models;

namespace DataMigrator.Web.Services;

public class MigrationJobService(
    MigrationDbContext context,
    ILogger<MigrationJobService> logger,
    Channel<MigrationJobModel> jobChannel)
{
    public async Task<Guid> CreateJobAsync(MigrationJobModel model)
    {
        var job = new MigrationJob
        {
            Id = model.Id,
            SpreadsheetId = model.SpreadsheetId,
            SheetName = model.SheetName,
            ColumnMappingsJson = JsonSerializer.Serialize(model.ColumnMappings),
            DatabaseType = model.DatabaseType,
            ConnectionString = model.ConnectionString,
            TargetTable = model.TargetTable,
            CreateNewTable = model.CreateNewTable,
            Status = MigrationStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            RecordsMigrated = 0,
            TotalRecords = 0
        };

        context.MigrationJobs.Add(job);
        await context.SaveChangesAsync();

        logger.LogInformation($"Created migration job {job.Id}");
        return job.Id;
    }

    public async Task EnqueueJobAsync(MigrationJobModel model)
    {
        await jobChannel.Writer.WriteAsync(model);
        logger.LogInformation($"Enqueued migration job {model.Id}");
    }

    public async Task<List<MigrationJobModel>> GetAllJobsAsync()
    {
        var jobs = await context.MigrationJobs
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync();

        return jobs.Select(MapToModel).ToList();
    }

    public async Task<MigrationJobModel?> GetJobByIdAsync(Guid id)
    {
        var job = await context.MigrationJobs.FindAsync(id);
        return job != null ? MapToModel(job) : null;
    }

    public async Task UpdateJobStatusAsync(Guid id, MigrationStatus status, string? errorMessage = null, int fetchDurationMs = 0, int insertDurationMs = 0)
    {
        var job = await context.MigrationJobs.FindAsync(id);
        if (job != null)
        {
            job.Status = status;
            
            if (status == MigrationStatus.InProgress && job.StartedAt == null)
            {
                job.StartedAt = DateTime.UtcNow;
            }
            else if (status == MigrationStatus.Completed || status == MigrationStatus.Failed)
            {
                job.CompletedAt = DateTime.UtcNow;
            }

            if (!string.IsNullOrEmpty(errorMessage))
            {
                job.ErrorMessage = errorMessage;
            }

            if (fetchDurationMs > 0)
            {
                job.FetchDurationMs = fetchDurationMs;
            }

            if (insertDurationMs > 0)
            {
                job.InsertDurationMs = insertDurationMs;
            }

            await context.SaveChangesAsync();
            logger.LogInformation($"Updated job {id} status to {status}");
        }
    }

    public async Task UpdateJobProgressAsync(Guid id, int recordsMigrated, int totalRecords)
    {
        var job = await context.MigrationJobs.FindAsync(id);
        if (job != null)
        {
            job.RecordsMigrated = recordsMigrated;
            job.TotalRecords = totalRecords;
            await context.SaveChangesAsync();
        }
    }

    public async Task DeleteJobAsync(Guid id)
    {
        var job = await context.MigrationJobs.FindAsync(id);
        if (job != null)
        {
            context.MigrationJobs.Remove(job);
            await context.SaveChangesAsync();
            logger.LogInformation($"Deleted migration job {id}");
        }
    }

    private MigrationJobModel MapToModel(MigrationJob job)
    {
        return new MigrationJobModel
        {
            Id = job.Id,
            SpreadsheetId = job.SpreadsheetId,
            SheetName = job.SheetName,
            ColumnMappings = JsonSerializer.Deserialize<List<ColumnMapping>>(job.ColumnMappingsJson) ?? new(),
            DatabaseType = job.DatabaseType,
            ConnectionString = job.ConnectionString,
            TargetTable = job.TargetTable,
            CreateNewTable = job.CreateNewTable,
            Status = job.Status,
            CreatedAt = job.CreatedAt,
            StartedAt = job.StartedAt,
            CompletedAt = job.CompletedAt,
            RecordsMigrated = job.RecordsMigrated,
            TotalRecords = job.TotalRecords,
            ErrorMessage = job.ErrorMessage,
            FetchDurationMs = job.FetchDurationMs,
            InsertDurationMs = job.InsertDurationMs
        };
    }
}
