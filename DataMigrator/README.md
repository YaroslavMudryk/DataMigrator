# Data Migrator

A Blazor-based web application for migrating data from Google Sheets to PostgreSQL or SQL Server databases.

## Features

### ✨ Core Functionality
- **Google Sheets Integration**: Connect to Google Sheets using service account authentication
- **Multi-Step Wizard**: User-friendly stepper interface for migration setup
- **Column Mapping**: Select specific columns and map data types for database storage
- **Database Support**: PostgreSQL and SQL Server
- **Background Processing**: Non-blocking migrations run in the background
- **Real-Time Progress**: SignalR-powered live updates during migration
- **Migration History**: Track all migrations with detailed status and error information
- **Rollback Support**: Delete migrated data on failure

### 🔥 Advanced Features
- **Rate Limiting**: Respects Google Sheets API limits (300 requests/min)
- **Batch Processing**: Efficient bulk inserts with 1000 rows per batch
- **Transaction Support**: All-or-nothing data migration with rollback capability
- **SQLite History**: Local database for migration job tracking
- **Data Type Mapping**: Automatic conversion between Google Sheets and database types

## Prerequisites

- .NET 10.0 SDK
- Google Cloud Service Account with Sheets API access
- PostgreSQL or SQL Server database (for target)

## Setup Instructions

### 1. Google Sheets API Configuration

1. Create a Google Cloud Project
2. Enable Google Sheets API
3. Create a Service Account
4. Download the service account JSON key file
5. Share your Google Sheet with the service account email

### 2. Application Configuration

Update `appsettings.json` with your configuration:

```json
{
  "ConnectionStrings": {
    "MigrationDb": "Data Source=migrations.db"
  },
  "GoogleSheets": {
    "ServiceAccountJsonPath": "path/to/your-service-account.json"
  }
}
```

### 3. Run the Application

```bash
cd DataMigrator.Web
dotnet run
```

Navigate to `https://localhost:5001` in your browser.

## Usage Guide

### Creating a New Migration

1. **Step 1: Connect to Google Sheets**
   - Enter your spreadsheet ID (found in the URL)
   - Load available sheets
   - Preview sheet structure with sample data

2. **Step 2: Column Mapping**
   - Select which columns to migrate
   - Assign target column names
   - Choose appropriate data types:
     - Text
     - Integer / BigInteger
     - Decimal
     - Boolean
     - DateTime / Date / Time
     - JSON (PostgreSQL) / NVARCHAR(MAX) (SQL Server)

3. **Step 3: Database Configuration**
   - Select database type (PostgreSQL or SQL Server)
   - Enter connection string
   - Test connection
   - Choose migration mode:
     - **Create New Table**: Automatically create table with mapped columns
     - **Use Existing Table**: Map to existing table columns

4. **Step 4: Review & Execute**
   - Review all settings
   - Start migration
   - Monitor real-time progress
   - View completion status

### Viewing Migration History

- Navigate to "Migration History" in the menu
- View all past migrations with:
  - Status badges (Pending, In Progress, Completed, Failed)
  - Source and target information
  - Record counts and progress
  - Duration and timestamps
  - Detailed error messages
- Actions:
  - View detailed information
  - Rollback failed migrations
  - Delete migration records

## Data Type Mappings

### PostgreSQL
- Text → TEXT
- Integer → INTEGER
- BigInteger → BIGINT
- Decimal → NUMERIC(18, 2)
- Boolean → BOOLEAN
- DateTime → TIMESTAMP
- Date → DATE
- Time → TIME
- Json → JSONB

### SQL Server
- Text → NVARCHAR(MAX)
- Integer → INT
- BigInteger → BIGINT
- Decimal → DECIMAL(18, 2)
- Boolean → BIT
- DateTime → DATETIME2
- Date → DATE
- Time → TIME
- Json → NVARCHAR(MAX)

## Architecture

### Services
- **GoogleSheetsService**: Handles Google Sheets API calls with rate limiting
- **PostgresService / SqlServerService**: Database-specific implementations
- **MigrationJobService**: Manages migration jobs and history
- **MigrationBackgroundService**: Processes migrations asynchronously
- **MigrationHub**: SignalR hub for real-time updates

### Models
- **MigrationJobModel**: Complete migration configuration
- **SheetInfo**: Google Sheets structure and sample data
- **ColumnMapping**: Source-to-target column mappings
- **MigrationProgress**: Real-time progress updates

### Data
- **MigrationDbContext**: SQLite context for migration history
- **MigrationJob**: Entity for storing job information

## Rate Limiting

The application implements a token bucket algorithm to respect Google Sheets API limits:
- Maximum 300 requests per minute
- Automatic throttling when limit is approached
- Shared rate limiter across all migrations

## Error Handling

### Failed Migrations
- Error messages are logged and stored
- Rollback option available for failed migrations
- Partial data can be deleted via the UI

### Common Issues
1. **Service account not configured**: Add JSON path to appsettings.json
2. **Sheet not accessible**: Share sheet with service account email
3. **Connection failed**: Verify database connection string
4. **Data type conversion errors**: Check sample data matches selected type

## Technology Stack

- **Framework**: ASP.NET Core 10.0 Blazor Server
- **Database**: 
  - SQLite (migration history)
  - PostgreSQL / SQL Server (target databases)
- **APIs**: Google Sheets API v4
- **Real-time**: SignalR
- **Background Processing**: Hosted Services with Channels

## Development

### Project Structure
```
DataMigrator.Web/
├── BackgroundServices/
│   └── MigrationBackgroundService.cs
├── Components/
│   ├── Layout/
│   ├── Pages/
│   │   └── Migration/
│   │       ├── NewMigration.razor
│   │       └── MigrationHistory.razor
│   └── Shared/
│       └── Stepper.razor
├── Data/
│   └── MigrationDbContext.cs
├── Models/
│   ├── DatabaseType.cs
│   ├── ColumnDataType.cs
│   ├── MigrationJobModel.cs
│   ├── MigrationStatus.cs
│   ├── SheetInfo.cs
│   └── TableSchema.cs
└── Services/
    ├── GoogleSheetsService.cs
    ├── IDatabaseService.cs
    ├── PostgresService.cs
    ├── SqlServerService.cs
    ├── MigrationJobService.cs
    ├── MigrationHub.cs
    └── MigrationHubService.cs
```

## Future Enhancements

- Excel file support (in addition to Google Sheets)
- MySQL and other database support
- Data transformation/validation rules
- Scheduled/recurring migrations
- Migration templates
- Column mapping presets
- Data preview before migration
- CSV import/export

## License

This project is available for use under standard software licensing terms.

## Support

For issues or questions, please check:
- Google Sheets API documentation
- Database-specific connection string formats
- Service account setup guides
