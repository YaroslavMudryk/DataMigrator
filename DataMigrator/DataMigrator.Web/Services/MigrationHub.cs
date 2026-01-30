using Microsoft.AspNetCore.SignalR;
using DataMigrator.Web.Models;

namespace DataMigrator.Web.Services;

public class MigrationHub : Hub
{
    public async Task SubscribeToJob(string jobId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, jobId);
    }

    public async Task UnsubscribeFromJob(string jobId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, jobId);
    }
}

public class MigrationHubService(IHubContext<MigrationHub> hubContext)
{
    public async Task SendProgressUpdate(Guid jobId, MigrationProgress progress)
    {
        await hubContext.Clients.Group(jobId.ToString()).SendAsync("ReceiveProgress", progress);
    }

    public async Task SendStatusUpdate(Guid jobId, MigrationStatus status, string? message = null)
    {
        await hubContext.Clients.Group(jobId.ToString()).SendAsync("ReceiveStatus", new
        {
            Status = status.ToString(),
            Message = message
        });
    }

    public async Task SendFetchedRowsUpdate(Guid jobId, int fetchedRowCount)
    {
        await hubContext.Clients.Group(jobId.ToString()).SendAsync("ReceiveFetchedRows", new
        {
            FetchedRowCount = fetchedRowCount
        });
    }

    public async Task SendTimingDetails(Guid jobId, int fetchDurationMs, int insertDurationMs)
    {
        await hubContext.Clients.Group(jobId.ToString()).SendAsync("ReceiveTimings", new
        {
            FetchDurationMs = fetchDurationMs,
            InsertDurationMs = insertDurationMs,
            TotalDurationMs = fetchDurationMs + insertDurationMs
        });
    }
}
