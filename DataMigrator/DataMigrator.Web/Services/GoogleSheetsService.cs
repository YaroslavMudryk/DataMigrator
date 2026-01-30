using DataMigrator.Web.Models;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using System.Text.RegularExpressions;

namespace DataMigrator.Web.Services;

public class GoogleSheetsService
{
    private readonly IConfiguration _configuration;
    private readonly SheetsService? _sheetsService;
    private readonly SemaphoreSlim _rateLimiter;
    private readonly ILogger<GoogleSheetsService> _logger;
    private DateTime _lastRequestTime = DateTime.UtcNow;
    private int _requestCount = 0;
    private readonly object _rateLimiterLock = new();

    // Google Sheets API limit: 60 requests per minute (per user)
    private const int MaxRequestsPerMinute = 60;
    private const int RateLimitWindowSeconds = 60;

    public GoogleSheetsService(IConfiguration configuration, ILogger<GoogleSheetsService> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _rateLimiter = new SemaphoreSlim(1, 1);

        try
        {
            var serviceAccountPath = _configuration["GoogleSheets:ServiceAccountJsonPath"];
            if (!string.IsNullOrEmpty(serviceAccountPath) && File.Exists(serviceAccountPath))
            {
                using var stream = new FileStream(serviceAccountPath, FileMode.Open, FileAccess.Read);
                var credential = GoogleCredential.FromStream(stream)
                    .CreateScoped(SheetsService.Scope.SpreadsheetsReadonly);

                _sheetsService = new SheetsService(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "Data Migrator"
                });
                
                _logger.LogInformation("Google Sheets service initialized successfully");
            }
            else
            {
                _logger.LogWarning("Google Sheets service account path not configured or file not found");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Sheets service");
        }
    }

    private async Task ApplyRateLimitAsync()
    {
        await _rateLimiter.WaitAsync();
        try
        {
            lock (_rateLimiterLock)
            {
                var now = DateTime.UtcNow;
                var elapsed = (now - _lastRequestTime).TotalSeconds;

                // Reset counter if window has passed
                if (elapsed >= RateLimitWindowSeconds)
                {
                    _requestCount = 0;
                    _lastRequestTime = now;
                }

                // If we've hit the limit, calculate wait time
                if (_requestCount >= MaxRequestsPerMinute)
                {
                    var waitTime = TimeSpan.FromSeconds(RateLimitWindowSeconds - elapsed);
                    if (waitTime.TotalSeconds > 0)
                    {
                        _logger.LogInformation($"Rate limit reached, waiting {waitTime.TotalSeconds:F1} seconds");
                        Thread.Sleep(waitTime);
                        _requestCount = 0;
                        _lastRequestTime = DateTime.UtcNow;
                    }
                }

                _requestCount++;
            }
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    public async Task<SheetInfo?> GetSheetStructureAsync(string spreadsheetId, string sheetName)
    {
        if (_sheetsService == null)
        {
            throw new InvalidOperationException("Google Sheets service is not initialized. Please configure the service account.");
        }

        try
        {
            await ApplyRateLimitAsync();

            // Get the first 4 rows (1 header + 3 sample rows)
            var range = $"{sheetName}!A1:ZZ4";
            var request = _sheetsService.Spreadsheets.Values.Get(spreadsheetId, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogWarning($"Sheet '{sheetName}' is empty");
                return null;
            }

            var sheetInfo = new SheetInfo
            {
                SheetName = sheetName
            };

            // First row contains headers
            var headers = response.Values[0];
            for (int i = 0; i < headers.Count; i++)
            {
                var columnName = headers[i]?.ToString() ?? $"Column{i + 1}";
                var cleanColumnName = SanitizeColumnName(columnName);
                sheetInfo.Columns.Add(new ColumnInfo
                {
                    Name = columnName,
                    Index = i,
                    IsSelected = false,
                    DataType = ColumnDataType.Text,
                    TargetColumnName = cleanColumnName
                });
            }

            // Next 3 rows are sample data
            for (int rowIndex = 1; rowIndex < Math.Min(4, response.Values.Count); rowIndex++)
            {
                var row = response.Values[rowIndex];
                var sampleRow = new List<object>();
                
                for (int colIndex = 0; colIndex < headers.Count; colIndex++)
                {
                    sampleRow.Add(colIndex < row.Count ? row[colIndex] : string.Empty);
                }
                
                sheetInfo.SampleRows.Add(sampleRow);
            }

            _logger.LogInformation($"Successfully retrieved structure for sheet '{sheetName}' with {sheetInfo.Columns.Count} columns");
            return sheetInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error retrieving sheet structure for '{sheetName}'");
            throw;
        }
    }

    public async Task<List<string>> GetSheetNamesAsync(string spreadsheetId)
    {
        if (_sheetsService == null)
        {
            throw new InvalidOperationException("Google Sheets service is not initialized. Please configure the service account.");
        }

        try
        {
            await ApplyRateLimitAsync();

            var request = _sheetsService.Spreadsheets.Get(spreadsheetId);
            var spreadsheet = await request.ExecuteAsync();

            var sheetNames = spreadsheet.Sheets
                .Select(s => s.Properties.Title)
                .ToList();

            _logger.LogInformation($"Found {sheetNames.Count} sheets in spreadsheet");
            return sheetNames;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving sheet names");
            throw;
        }
    }

    public async Task<List<IList<object>>> GetAllRowsAsync(string spreadsheetId, string sheetName, Action<int>? onProgressUpdate = null)
    {
        if (_sheetsService == null)
        {
            throw new InvalidOperationException("Google Sheets service is not initialized.");
        }

        try
        {
            var allRows = new List<IList<object>>();
            var batchSize = 5000; // Fetch 5000 rows at a time
            var startRow = 2; // Skip header row
            var hasMoreData = true;

            while (hasMoreData)
            {
                await ApplyRateLimitAsync();

                var endRow = startRow + batchSize - 1;
                var range = $"{sheetName}!A{startRow}:ZZ{endRow}";
                
                var request = _sheetsService.Spreadsheets.Values.Get(spreadsheetId, range);
                var response = await request.ExecuteAsync();

                if (response.Values != null && response.Values.Count > 0)
                {
                    allRows.AddRange(response.Values);
                    startRow = endRow + 1;
                    
                    // Notify about progress
                    onProgressUpdate?.Invoke(allRows.Count);
                    
                    // If we got fewer rows than requested, we've reached the end
                    if (response.Values.Count < batchSize)
                    {
                        hasMoreData = false;
                    }
                }
                else
                {
                    hasMoreData = false;
                }

                _logger.LogInformation($"Fetched {response.Values?.Count ?? 0} rows (total: {allRows.Count})");
            }

            return allRows;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all rows");
            throw;
        }
    }

    public bool IsConfigured()
    {
        return _sheetsService != null;
    }

    private string SanitizeColumnName(string columnName)
    {
        if (string.IsNullOrWhiteSpace(columnName))
            return "Column";
        
        // Replace spaces with underscores and remove invalid characters
        var sanitized = Regex.Replace(columnName, @"[^\w]", "_");
        
        // Remove leading underscores and trim multiple underscores
        sanitized = Regex.Replace(sanitized, @"_+", "_").Trim('_');
        
        // Ensure it doesn't start with a number or underscore
        if (sanitized.Length == 0 || char.IsDigit(sanitized[0]))
            sanitized = "col_" + sanitized;
        
        return sanitized;
    }
}
