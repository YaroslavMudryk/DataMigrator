# Quick Start Guide

## Prerequisites

1. **.NET 10.0 SDK** installed
2. **Google Cloud Service Account** with Sheets API enabled
3. **Database** (PostgreSQL or SQL Server) for target data

## Step 1: Google Service Account Setup

1. Go to [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select existing one
3. Enable **Google Sheets API**:
   - Navigation Menu → APIs & Services → Library
   - Search for "Google Sheets API"
   - Click "Enable"

4. Create Service Account:
   - Navigation Menu → IAM & Admin → Service Accounts
   - Click "Create Service Account"
   - Give it a name (e.g., "data-migrator")
   - Grant it "Editor" role
   - Click "Done"

5. Create JSON Key:
   - Click on the service account
   - Go to "Keys" tab
   - Click "Add Key" → "Create new key"
   - Choose "JSON" format
   - Download the file
   - Save it to your project (e.g., `credentials/service-account.json`)

6. Copy the service account email (looks like: `data-migrator@project-id.iam.gserviceaccount.com`)

## Step 2: Share Google Sheet

1. Open your Google Sheet
2. Click "Share" button
3. Paste the service account email
4. Grant "Viewer" or "Editor" access
5. Copy the spreadsheet ID from the URL:
   ```
   https://docs.google.com/spreadsheets/d/SPREADSHEET_ID_HERE/edit
   ```

## Step 3: Configure Application

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "MigrationDb": "Data Source=migrations.db"
  },
  "GoogleSheets": {
    "ServiceAccountJsonPath": "credentials/service-account.json"
  }
}
```

Update the path to your service account JSON file.

## Step 4: Run Application

```bash
cd DataMigrator.Web
dotnet run
```

Open browser: `https://localhost:5001`

## Step 5: Create Your First Migration

1. Click **"Create New Migration"**

2. **Step 1 - Google Sheets**:
   - Enter your Spreadsheet ID
   - Click "Load Sheets"
   - Select a sheet
   - Click "Load Sheet Preview"

3. **Step 2 - Column Mapping**:
   - Check columns you want to migrate
   - Set target column names
   - Choose appropriate data types
   - Click "Next"

4. **Step 3 - Database**:
   - Select database type (PostgreSQL or SQL Server)
   - Enter connection string:
     
     **PostgreSQL**:
     ```
     Host=localhost;Port=5432;Database=mydb;Username=user;Password=pass
     ```
     
     **SQL Server**:
     ```
     Server=localhost;Database=mydb;User Id=sa;Password=pass;TrustServerCertificate=True
     ```
   
   - Click "Test Connection"
   - Choose "Create New Table" or "Use Existing Table"
   - Enter table name
   - Click "Next"

5. **Step 4 - Review & Execute**:
   - Review all settings
   - Click "Finish" to start migration
   - Watch real-time progress

## Example Connection Strings

### PostgreSQL (Local)
```
Host=localhost;Port=5432;Database=mydb;Username=postgres;Password=mypassword
```

### PostgreSQL (Cloud - e.g., Supabase)
```
Host=db.xxxxx.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=your-password
```

### SQL Server (Local)
```
Server=localhost;Database=mydb;User Id=sa;Password=YourStrong@Password;TrustServerCertificate=True
```

### SQL Server (Azure)
```
Server=yourserver.database.windows.net;Database=mydb;User Id=admin;Password=password;Encrypt=True
```

## Troubleshooting

### "Google Sheets service is not configured"
- Check that the service account JSON path in `appsettings.json` is correct
- Verify the file exists and is readable
- Ensure the path is relative to the application root or use absolute path

### "Failed to load sheets: 403 Forbidden"
- Sheet not shared with service account
- Share the sheet with the service account email
- Grant at least "Viewer" permission

### "Connection failed"
- Check connection string syntax
- Verify database is running
- Check firewall rules
- Test connection using database client first

### "Failed to convert value"
- Data type mismatch
- Check sample values in Step 2
- Choose appropriate data type for the column
- Empty/null values are handled automatically

## Data Type Guidelines

| Source Data | Recommended Type |
|------------|------------------|
| Plain text | Text |
| Numbers (no decimals) | Integer |
| Large numbers | BigInteger |
| Money, prices | Decimal |
| Yes/No, True/False | Boolean |
| Full date & time | DateTime |
| Date only | Date |
| Time only | Time |
| JSON strings | Json (PostgreSQL) or Text (SQL Server) |

## Tips

1. **Start Small**: Test with a few rows first by creating a test sheet
2. **Preview Data**: Always check the sample rows in Step 1
3. **Test Connection**: Always test database connection before proceeding
4. **Monitor Progress**: Watch the progress bar in Step 4
5. **Check History**: View migration history for details and errors

## Next Steps

- View [README.md](README.md) for full documentation
- Check migration history for completed jobs
- Set up scheduled migrations (future feature)
- Explore column mapping templates (future feature)

## Support

For issues:
1. Check the migration history for error details
2. Review Google Sheets API quotas
3. Verify database connection and permissions
4. Check application logs in console
