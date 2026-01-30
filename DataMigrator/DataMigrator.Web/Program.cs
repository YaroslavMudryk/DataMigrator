using DataMigrator.Web.Components;
using DataMigrator.Web.Data;
using DataMigrator.Web.Services;
using DataMigrator.Web.BackgroundServices;
using DataMigrator.Web.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace DataMigrator.Web;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        // Configure SQLite for migration history
        builder.Services.AddDbContext<MigrationDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("MigrationDb") 
                ?? "Data Source=migrations.db"));

        // Register channel for job queue
        builder.Services.AddSingleton(Channel.CreateUnbounded<MigrationJobModel>());

        // Register services
        builder.Services.AddSingleton<GoogleSheetsService>();
        builder.Services.AddScoped<PostgresService>();
        builder.Services.AddScoped<SqlServerService>();
        builder.Services.AddScoped<MigrationJobService>();
        builder.Services.AddSingleton<MigrationHubService>();
        builder.Services.AddSingleton<ResourceService>();

        // Register SignalR
        builder.Services.AddSignalR();

        // Register background service
        builder.Services.AddHostedService<MigrationBackgroundService>();

        var app = builder.Build();

        // Ensure database is created
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<MigrationDbContext>();
            dbContext.Database.EnsureCreated();
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();

        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        // Map SignalR hub
        app.MapHub<MigrationHub>("/migration-hub");

        app.Run();
    }
}
